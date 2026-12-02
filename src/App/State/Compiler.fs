namespace REPL.State

open Fable.Core
open Fable.Core.JsInterop
open Fable.Ripple
open Thoth.Json.JavaScript
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Worker.Protocol
open REPL.I18n

/// `holding` is the preset the worker uses, `wanted` the one being loaded.
type CompilerStatus =
    | Starting of wanted: REPL.Presets.Preset
    | Switching of holding: REPL.Presets.Preset * wanted: REPL.Presets.Preset
    | Ready of holding: REPL.Presets.Preset
    /// A failed switch stays Ready on the preset it held.
    | Failed of reason: string

    /// The wanted preset while one loads.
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

    let private compilerUrl = served "js/repl/bundle.min.js"

    let private manifestUrl (preset: string) = served $"presets/%s{preset}.json"

    /// Base path of every library import the compiler emits.
    let private libraryUrl = served "js/repl/fable-library-js"

    let private catalogueUrl = served "presets/index.json"

    let private status =
        Var.create (Failed "The compiler has not been started.")

    /// Empty until the catalogue is fetched.
    let private catalogue = Var.create Array.empty<Catalogued>

    let private version = Var.create ""
    let private busy = Var.create false
    let private messages = Var.create Array.empty<Diagnostic>
    let private classes = Var.create Array.empty<Classification>
    let private output = Var.create ""
    let private times = Var.create None

    let currentStatus: Signal<CompilerStatus> = status

    let presets: Signal<REPL.Presets.Preset list> =
        catalogue
        |> Signal.map (fun sets ->
            sets
            |> Array.toList
            |> List.map (fun set -> REPL.Presets.describe set.Name)
        )

    let currentPreset: Signal<REPL.Presets.Preset option> =
        status |> Signal.map _.Preset

    /// Packages of the wanted preset, available before the switch completes.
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

    let private runs = Var.create 0

    /// Counts finished Run requests, which restart the preview even when the output is unchanged.
    let reruns: Signal<int> = runs

    let mutable private running = 0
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

    let mutable private nextId = 0

    /// Id of the newest check or compile. Answers to older ones are dropped.
    let mutable private live = 0

    let private waiting =
        System.Collections.Generic.Dictionary<int, obj -> unit>()

    /// Load requests carry no id, so their waiters are keyed by preset name.
    let mutable private loading: (string * (unit -> unit) * (exn -> unit)) list =
        []

    /// A waiter on a preset that is no longer wanted is never answered.
    let private settleLoad (name: string) =
        let next =
            match status.Peek() with
            | Switching(_, wanted) -> Some wanted.Name
            | _ -> None

        let waiters = loading
        loading <- []

        for wanted, resolve, reject in waiters do
            match next with
            | Some next when wanted = next ->
                loading <- (wanted, resolve, reject) :: loading
            | Some next ->
                reject (exn $"Loading %s{wanted} was abandoned for %s{next}.")
            | None when wanted = name -> resolve ()
            | None ->
                reject (exn $"Loading %s{wanted} was abandoned for %s{name}.")

    let private failLoad (reason: string) =
        let waiters = loading
        loading <- []

        for _, _, reject in waiters do
            reject (exn reason)

    let private manifests =
        System.Collections.Generic.Dictionary<string, Manifest>()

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

    /// Runs when the worker answers the load in flight.
    let mutable private sendPending: (unit -> unit) = id

    let private settled (name: string) =
        Signal.batch (fun () ->
            status.Set(Ready(REPL.Presets.describe name))
            sendPending ()
        )

        settleLoad name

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
        // The worker keeps the preset it held.
        | Ok(LoadFailed(name, message)) ->
            settled name

            report (Language.t.SetNotSwapped name message)
        | Ok(Checked(id, diagnostics)) when id = live ->
            messages.Set diagnostics
        | Ok(Classified(id, items)) when id = live -> classes.Set items
        | Ok(Compiled(id, code, diagnostics, stats)) when id = live ->
            Signal.batch (fun () ->
                output.Set code
                messages.Set diagnostics
                times.Set(Some stats)
                busy.Set false

                if id = running then
                    runs.Set(runs.Peek() + 1)
            )
        | Ok(FoundTooltip(id, lines)) -> settle id lines
        | Ok(FoundCompletions(id, completions)) -> settle id completions
        | Ok(FoundDescription(id, tooltips)) -> settle id tooltips
        | Ok(FoundUses(id, occurrences)) -> settle id occurrences
        | Ok(FoundDeclaration(id, location)) -> settle id location
        | Ok(Crashed(id, message)) ->
            JS.console.error ("[compiler] " + message)

            // The checker survives a crash.
            if id = live then
                busy.Set false
                report message
            else
                settle id (box Array.empty<obj>)
        | Ok _ -> ()
        | Error message -> JS.console.error ("[compiler] " + message)

    /// The Vite dev server answers an unknown path with index.html and a 200.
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

    let private resolve (manifest: Manifest) =
        let precompiled = manifest.Precompiled

        { manifest with
            Assemblies =
                manifest.Assemblies
                |> Array.map (fun (name, path) -> name, served path)
            Precompiled =
                { precompiled with
                    Files =
                        precompiled.Files
                        |> Array.map (fun (source, rootModule, path) ->
                            source, rootModule, served path
                        )
                    InlineExprChunks = precompiled.InlineExprChunks |> Array.map served
                }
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
                    let manifest = resolve (unbox<Manifest> value)
                    manifests[name] <- manifest
                    return manifest
        }

    /// Without this, a compile that produces the same output as the last one notifies nobody.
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

    /// The only other preset that defines `name`, when the current one does not.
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

    /// Falls back to the first catalogued preset when `wanted` is not catalogued.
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
        // The worker is never reached, so it never answers.
        |> Promise.catchEnd (fun error ->
            status.Set(Failed error.Message)
            failLoad error.Message
        )

    let private sendLoad (wanted: REPL.Presets.Preset) =
        fetchManifest wanted.Name
        |> Promise.map (fun manifest -> send (Load manifest))
        |> Promise.catchEnd (fun error ->
            // The worker was never asked, so it never answers.
            match status.Peek() with
            | Switching(holding, _) ->
                status.Set(Ready holding)

                report (
                    Language.t.SetNotLoaded
                        wanted.Name
                        holding.Name
                        error.Message
                )
            | _ -> status.Set(Failed error.Message)

            failLoad error.Message
            sendPending <- id
        )

    /// Resolves once the worker holds `wanted`, rejects if it never will.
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
        // The worker answers one load at a time.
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

    let run (code: string) =
        compile code
        running <- live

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

    /// Reading the status reschedules the first check once the compiler is ready.
    let watch (code: Signal<string>) (delay: int) =
        let mutable pending = 0

        Signal.autorun (fun () ->
            let text = code.Value

            if status.Value.IsReady then
                JS.clearTimeout pending
                pending <- JS.setTimeout (fun () -> check text) delay
        )
