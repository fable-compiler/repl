namespace REPL.State

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Thoth.Json.JavaScript
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Worker.Protocol

/// Every state the compiler can be in, and in each one the library set it holds and the one
/// it is on the way to. Keeping the wanted set here is what lets a switch asked for during a
/// load be carried out instead of dropped.
type CompilerStatus =
    | Starting of wanted: REPL.Presets.Preset
    | Switching of holding: REPL.Presets.Preset * wanted: REPL.Presets.Preset
    | Ready of holding: REPL.Presets.Preset
    /// Nothing is loaded, or a start failed. A failed switch stays Ready on what it held.
    | Failed of reason: string

    /// What the UI names as the current set, which is where it is going while it moves.
    member this.Preset =
        match this with
        | Starting wanted
        | Switching(_, wanted)
        | Ready wanted -> Some wanted
        | Failed _ -> None

    member this.IsLoading =
        match this with
        | Starting _
        | Switching _ -> true
        | _ -> false

module Compiler =

    let private compilerUrl = "/js/repl/bundle.min.js"

    let private manifestUrl (preset: string) = $"/presets/%s{preset}.json"

    /// Passed to the compiler as the base path of every library import it emits, so the
    /// generated code resolves without rewriting.
    let private libraryUrl = "/js/repl/fable-library-js"

    let private catalogueUrl = "/presets/index.json"

    let private status =
        Var.create (Failed "The compiler has not been started.")

    /// Every set the build catalogued, in the order it wrote them. Empty until the catalogue
    /// has been fetched, which is the first thing the app does.
    let private catalogue = Var.create Array.empty<Catalogued>

    let private version = Var.create ""
    let private busy = Var.create false
    let private messages = Var.create Array.empty<Diagnostic>
    let private classes = Var.create Array.empty<Classification>
    let private output = Var.create ""
    let private times = Var.create None

    let currentStatus: Signal<CompilerStatus> = status

    /// Every library set on offer, described as REPL.Presets describes it.
    let presets: Signal<REPL.Presets.Preset list> =
        catalogue
        |> Signal.map (fun sets ->
            sets
            |> Array.toList
            |> List.map (fun set -> REPL.Presets.describe set.Name)
        )

    /// The library set the code is compiled against, or the one it is about to be.
    let currentPreset: Signal<REPL.Presets.Preset option> =
        status |> Signal.map _.Preset

    /// Every package that library set offers, as an id and a version. Read from the
    /// catalogue, so it names the set the UI is showing even before the switch lands.
    let currentPackages: Signal<(string * string)[]> =
        Signal.computed (fun () ->
            match status.Value.Preset with
            | Some wanted ->
                catalogue.Value
                |> Array.tryFind (fun set -> set.Name = wanted.Name)
                |> Option.map _.Packages
                |> Option.defaultValue Array.empty
            | None -> Array.empty
        )

    let fableVersion: Signal<string> = version
    let isBusy: Signal<bool> = busy
    let diagnostics: Signal<Diagnostic[]> = messages
    let classification: Signal<Classification[]> = classes
    let generated: Signal<string> = output
    let timings: Signal<Timings option> = times

    let errorCount =
        messages
        |> Signal.map (
            Array.filter (fun message -> message.IsError) >> Array.length
        )

    let warningCount =
        messages
        |> Signal.map (
            Array.filter (fun message -> message.IsWarning) >> Array.length
        )

    let mutable private instance: Worker option = None

    /// Every request carries an id, so an answer can be matched to what asked for it.
    let mutable private nextId = 0

    /// The newest check or compile. An answer to an older one describes code that has already
    /// been edited, so it is dropped rather than shown.
    let mutable private live = 0

    /// Tooltips and completions are asked for one at a time and awaited, so each is resolved
    /// by id rather than pushed into a signal.
    let private waiting =
        System.Collections.Generic.Dictionary<int, obj -> unit>()

    /// A library set is loaded by a request that carries no id, so what waits on one is held
    /// here rather than in the table above, each under the set it is waiting for.
    let mutable private loading: (string * (unit -> unit) * (exn -> unit)) list =
        []

    /// Settles every waiter on `name`, and fails the rest: a waiter for a set that is no
    /// longer on the way is never going to be answered.
    let private settleLoad (name: string) =
        let waiters = loading
        loading <- []

        for wanted, resolve, reject in waiters do
            if wanted = name then
                resolve ()
            else
                reject (exn $"Loading %s{wanted} was abandoned for %s{name}.")

    let private failLoad (reason: string) =
        let waiters = loading
        loading <- []

        for _, _, reject in waiters do
            reject (exn reason)

    /// Fetched once each: a library set holds nothing that changes while the page is open.
    let private manifests =
        System.Collections.Generic.Dictionary<string, Manifest>()

    /// The panel is where anything that stops a compile is reported, so a failure that never
    /// reached the compiler is reported there too rather than only in the console.
    let private report (message: string) =
        messages.Set
            [|
                {
                    FileName = REPL.Worker.Protocol.fileName
                    StartLine = 1
                    StartColumn = 0
                    EndLine = 1
                    EndColumn = 0
                    Message = message
                    Severity = Severity.Error
                    Code = "REPL"
                }
            |]

    let private settle (id: int) (value: obj) =
        match waiting.TryGetValue id with
        | true, resolve ->
            waiting.Remove id |> ignore

            resolve value
        | _ -> ()

    let private send (request: Request) =
        match instance with
        | Some worker ->
            worker.postMessage (Encode.toString 0 (requestEncoder request))
        | None -> ()

    /// Sent only once the worker has answered, so a switch asked for while one was in flight
    /// is carried out rather than dropped.
    let mutable private sendPending: (unit -> unit) = id

    let private settled (name: string) =
        status.Set(Ready(REPL.Presets.describe name))
        settleLoad name
        sendPending ()

    let private receive (payload: string) =
        match Decode.fromString responseDecoder payload with
        | Ok(Started value) ->
            version.Set value

            match status.Peek() with
            | Starting wanted
            | Switching(_, wanted)
            | Ready wanted -> settled wanted.Name
            | Failed _ -> ()
        | Ok(Loaded name) -> settled name
        | Ok(StartFailed message) ->
            status.Set(Failed message)
            failLoad message
            sendPending <- id
        // The worker swapped nothing, so the session carries on against what it still holds.
        | Ok(LoadFailed(name, message)) ->
            settled name

            report
                $"The library set could not be swapped, so %s{name} is still in use. %s{message}"
        | Ok(Checked(id, diagnostics)) when id = live ->
            messages.Set diagnostics
        | Ok(Classified(id, items)) when id = live -> classes.Set items
        | Ok(Compiled(id, code, diagnostics, stats)) when id = live ->
            output.Set code
            messages.Set diagnostics
            times.Set(Some stats)
            busy.Set false
        | Ok(FoundTooltip(id, lines)) -> settle id lines
        | Ok(FoundCompletions(id, completions)) -> settle id completions
        | Ok(FoundDescription(id, tooltips)) -> settle id tooltips
        | Ok(FoundUses(id, occurrences)) -> settle id occurrences
        | Ok(FoundDeclaration(id, location)) -> settle id location
        | Ok(Crashed(id, message)) ->
            JS.console.error ("[compiler] " + message)

            // A crash answers one request. The checker is intact, so the session is too:
            // a compile reports it and a query resolves empty rather than hanging.
            if id = live then
                busy.Set false
                report message
            else
                settle id (box Array.empty<obj>)
        | Ok _ -> ()
        | Error message -> JS.console.error ("[compiler] " + message)

    /// A dev server answers an unknown path with the application shell under a 200, so an
    /// ok response is not enough to know the body is JSON.
    let private fetchJson (url: string) : JS.Promise<obj option> =
        promise {
            let! response = fetch url

            if response.ok then
                return!
                    response.json ()
                    |> Promise.map Some
                    |> Promise.catch (fun _ -> None)
            else
                return None
        }

    let private fetchManifest (name: string) : JS.Promise<Manifest> =
        promise {
            match manifests.TryGetValue name with
            | true, manifest -> return manifest
            | _ ->
                let url = manifestUrl name
                let! value = fetchJson url

                match value with
                | None -> return failwith $"No preset at %s{url}"
                | Some value ->
                    let manifest = unbox<Manifest> value
                    manifests[name] <- manifest
                    return manifest
        }

    /// Dropped when the editor is handed different code, and when the library set changes:
    /// without this a compile that produces the same output as the last one is not a change,
    /// and nothing downstream reacts.
    let clear () =
        output.Set ""
        times.Set None
        messages.Set Array.empty
        classes.Set Array.empty

    let private fetchCatalogue () : JS.Promise<Catalogued[]> =
        promise {
            let! value = fetchJson catalogueUrl

            match value with
            | None -> return failwith $"No library sets at %s{catalogueUrl}"
            | Some value ->
                let sets = unbox<Catalogued[]> value

                if Array.isEmpty sets then
                    return failwith $"%s{catalogueUrl} lists no library set"
                else
                    catalogue.Set sets
                    return sets
        }

    /// The library set a name belongs to when the loaded set does not define it, which is
    /// what turns "'Feliz' is not defined" into something a reader can act on.
    let holderOf (name: string) : REPL.Presets.Preset option =
        let sets = catalogue.Peek()

        let defines (set: Catalogued) = Array.contains name set.Names

        match status.Peek().Preset with
        | Some current when
            sets |> Array.exists (fun set -> set.Name = current.Name)
            ->
            let held = sets |> Array.filter (fun set -> set.Name = current.Name)

            if held |> Array.exists defines then
                None
            else
                sets
                |> Array.filter defines
                |> function
                    | [| other |] -> Some(REPL.Presets.describe other.Name)
                    | _ -> None
        | _ -> None

    /// Boots the worker against the first set the build catalogued, or `wanted` when the
    /// caller has one in mind. Everything else waits on the catalogue, so this runs first.
    let start (wanted: string option) =
        let worker: Worker =
            emitJsExpr
                ()
                "new Worker(new URL('../Worker/Main.js', import.meta.url), { type: 'module' })"

        instance <- Some worker

        worker.addEventListener (
            "message",
            fun event ->
                let payload: string = event?data

                if not (isNullOrUndefined payload) then
                    receive payload
        )

        promise {
            let! sets = fetchCatalogue ()

            let name =
                wanted
                |> Option.filter (fun name ->
                    sets |> Array.exists (fun set -> set.Name = name)
                )
                |> Option.defaultValue sets[0].Name

            status.Set(Starting(REPL.Presets.describe name))

            let! manifest = fetchManifest name

            send (Start(compilerUrl, manifest))
        }
        // Nothing else reports this: the worker is never reached, so it cannot answer.
        |> Promise.catchEnd (fun error ->
            status.Set(Failed error.Message)
            failLoad error.Message
        )

    let private sendLoad (wanted: REPL.Presets.Preset) =
        fetchManifest wanted.Name
        |> Promise.map (fun manifest -> send (Load manifest))
        |> Promise.catchEnd (fun error ->
            // The worker was never asked, so it will not answer and nothing else can settle
            // this. What it held is still loaded.
            match status.Peek() with
            | Switching(holding, _) ->
                status.Set(Ready holding)

                report
                    $"%s{wanted.Name} could not be loaded, so %s{holding.Name} is still in use. %s{error.Message}"
            | _ -> status.Set(Failed error.Message)

            failLoad error.Message
        )

    /// Builds the checker against another library set. Resolves once the worker holds it, so
    /// what is compiled next is compiled against it, and rejects if it never will.
    let load (wanted: REPL.Presets.Preset) : JS.Promise<unit> =
        match status.Peek() with
        | Ready holding when holding = wanted -> Promise.lift ()
        | Failed reason -> Promise.reject (exn reason)
        | Ready holding ->
            Promise.create (fun resolve reject ->
                loading <- (wanted.Name, resolve, reject) :: loading
                status.Set(Switching(holding, wanted))
                clear ()
                sendLoad wanted
            )
        // A load is in flight. The worker answers one request at a time, so this one is sent
        // when that answer arrives rather than now.
        | Starting _
        | Switching _ ->
            Promise.create (fun resolve reject ->
                loading <- (wanted.Name, resolve, reject) :: loading

                sendPending <-
                    fun () ->
                        sendPending <- id

                        match status.Peek() with
                        | Ready holding when holding <> wanted ->
                            status.Set(Switching(holding, wanted))
                            clear ()
                            sendLoad wanted
                        | _ -> settleLoad wanted.Name
            )

    /// What FCS and Fable are told, built from the settings and the chosen target.
    let private options () =
        let target = Settings.target.Value

        [|
            "--define:FABLE_COMPILER"
            "--define:FABLE_COMPILER_5"
            "--langversion:preview"

            if Settings.defineDebug.Value then
                "--define:DEBUG"

            $"--define:FABLE_COMPILER_%s{target.Name.ToUpperInvariant()}"

            if Settings.typedArrays.Value then
                "--typedArrays"
        |]

    let compile (code: string) =
        if status.Peek().IsReady then
            nextId <- nextId + 1

            live <- nextId
            busy.Set true

            send (
                Compile(
                    live,
                    code,
                    Settings.target.Value.Short,
                    libraryUrl,
                    options ()
                )
            )

    let private check (code: string) =
        if status.Peek().IsReady && not (busy.Peek()) then
            nextId <- nextId + 1

            live <- nextId
            send (Check(live, code, options ()))

    /// The answer is unboxed against what the response decoder built for this id.
    let private ask (build: int -> Request) : JS.Promise<'T> =
        Promise.create (fun resolve _ ->
            nextId <- nextId + 1

            waiting.Add(nextId, fun value -> resolve (unbox value))
            send (build nextId)
        )

    /// Nothing can be asked before the checker exists.
    let private tryAsk (build: int -> Request) : JS.Promise<'T option> =
        if status.Peek().IsReady then
            ask build |> Promise.map Some
        else
            Promise.lift None

    let tooltip
        (line: int)
        (column: int)
        (lineText: string)
        : JS.Promise<ToolTip[] option>
        =
        tryAsk (fun id -> Tooltip(id, line, column, lineText))

    let complete
        (line: int)
        (column: int)
        (lineText: string)
        : JS.Promise<Completion[] option>
        =
        tryAsk (fun id -> Complete(id, line, column, lineText))

    let describe (name: string) : JS.Promise<ToolTip[] option> =
        tryAsk (fun id -> Describe(id, name))

    let uses
        (line: int)
        (column: int)
        (lineText: string)
        : JS.Promise<Occurrence[] option>
        =
        tryAsk (fun id -> Rename(id, line, column, lineText))

    let declaration
        (line: int)
        (column: int)
        (lineText: string)
        : JS.Promise<Declaration>
        =
        tryAsk (fun id -> Declaration(id, line, column, lineText))
        |> Promise.map (Option.defaultValue NotDeclared)

    /// Type-checks as the code settles, so diagnostics do not wait for Run. Reading the status
    /// as well is what makes the first check happen: it is scheduled again once the compiler
    /// is ready, rather than being dropped while it was still starting.
    let watch (code: Signal<string>) (delay: int) =
        let mutable pending = 0

        Signal.autorun (fun () ->
            let text = code.Value

            if status.Value.IsReady then
                JS.clearTimeout pending
                pending <- JS.setTimeout (fun () -> check text) delay
        )
