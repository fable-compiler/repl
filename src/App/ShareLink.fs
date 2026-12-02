module REPL.ShareLink

open Fable.Core
open Fable.Core.JsInterop
open Glutinum.Web
open type Glutinum.Web.Exports
open REPL.Targets
open REPL.I18n

type Shared =
    {
        Code: string
        /// None for the default page.
        Html: string option
        Css: string
        Libs: string option
        Target: Target option
    }

type Link =
    | NoLink
    | Decoded of Shared
    | Deflated of payload: string
    | Gist of id: string
    | Unreadable of reason: string

let private uriDecode (value: string) : string =
    try
        emitJsExpr value "decodeURIComponent($0)"
    with _ ->
        value

let private unpack (value: string) : string option =
    if value = "" then
        Some ""
    else
        try
            let text = LZString.decompressFromEncodedURIComponent(uriDecode value)

            if isNullOrUndefined text || text = "" then None else Some text
        with _ ->
            None

let private pairs (query: string) =
    query.Split '&'
    |> Array.choose (fun part ->
        match part.IndexOf '=' with
        | -1
        | 0 -> None
        | index -> Some(part.Substring(0, index), part.Substring(index + 1))
    )
    |> Map.ofArray

let private parseParts (parts: Map<string, string>) =
    let read name damaged =
        match parts |> Map.tryFind name with
        | None -> Ok None
        | Some value ->
            match unpack value with
            | Some text -> Ok(Some text)
            | None -> Error damaged

    match
        read "code" Language.t.LinkCodeDamaged,
        read "html" Language.t.LinkHtmlDamaged,
        read "css" Language.t.LinkCssDamaged
    with
    | Ok(Some code), Ok html, Ok css ->
        Decoded
            {
                Code = code
                Html = html |> Option.filter (fun html -> html <> "")
                Css = css |> Option.defaultValue ""
                Libs = parts |> Map.tryFind "libs" |> Option.map uriDecode
                Target = None
            }
    | Ok None, _, _ -> Unreadable Language.t.LinkHasNoCode
    | Error reason, _, _
    | _, Error reason, _
    | _, _, Error reason -> Unreadable reason

let private parseGist (id: string) =
    if id <> "" && id |> Seq.forall System.Char.IsLetterOrDigit then
        Gist id
    else
        Unreadable Language.t.LinkBadGist

let parse (hash: string) : Link =
    let hash = hash.TrimStart '#'

    // v2 is deflate-raw + base64url of the JSON array [code, libs, target, css, html].
    if hash.StartsWith "v2=" then
        Deflated(hash.Substring 3)
    else
        // `#?code=&html=&css=` and `#?gist=` are the previous REPL's, `#libs=&code=` early builds'.
        let parts = pairs (hash.TrimStart '?')

        match parts |> Map.tryFind "gist" with
        | Some id -> parseGist id
        | None ->
            if parts.ContainsKey "code" then
                parseParts parts
            else
                NoLink

let private deflate (text: string) : JS.Promise<byte[]> =
    emitJsExpr
        text
        "new Response(new Blob([$0]).stream().pipeThrough(new CompressionStream('deflate-raw'))).arrayBuffer().then(b => new Uint8Array(b))"

let private inflate (bytes: byte[]) : JS.Promise<string> =
    emitJsExpr
        bytes
        "new Response(new Blob([$0]).stream().pipeThrough(new DecompressionStream('deflate-raw'))).text()"

let private toBase64Url (bytes: byte[]) =
    let binary = bytes |> Array.map char |> System.String
    let base64 = btoa binary

    base64.Replace('+', '-').Replace('/', '_').TrimEnd '='

let private ofBase64Url (text: string) : byte[] =
    let base64 = text.Replace('-', '+').Replace('_', '/')
    let binary = atob base64

    binary.ToCharArray() |> Array.map byte

let private damaged = Language.t.LinkDamaged

let private decodePayload (json: string) =
    let items: obj = JS.JSON.parse json

    let field (index: int) : string option =
        let value: obj = items?(index)

        if jsTypeof value = "string" then
            Some(unbox<string> value)
        else
            None

    if not (JS.Constructors.Array.isArray items) then
        failwith damaged

    match field 0 with
    | None -> failwith damaged
    | Some code ->
        {
            Code = code
            Libs = field 1
            Target =
                field 2
                |> Option.bind (fun short ->
                    Target.all |> List.tryFind (fun target -> target.Short = short)
                )
            Css = field 3 |> Option.defaultValue ""
            Html = field 4
        }

let private openDeflated (payload: string) : JS.Promise<Shared> =
    promise {
        let! json = ofBase64Url payload |> inflate
        return decodePayload json
    }
    |> Promise.catch (fun _ -> failwith damaged)

let build (shared: Shared) : JS.Promise<string> =
    let fields: obj[] =
        [|
            box shared.Code
            shared.Libs |> Option.toObj |> box
            shared.Target |> Option.map _.Short |> Option.toObj |> box
            box shared.Css
            shared.Html |> Option.toObj |> box
        |]

    let used =
        fields
        |> Array.findIndexBack (fun field ->
            not (isNullOrUndefined field) && unbox<string> field <> ""
        )

    JS.JSON.stringify fields[..used]
    |> deflate
    |> Promise.map (fun bytes -> "#v2=" + toBase64Url bytes)

type private GistFile =
    abstract filename: string
    abstract content: string
    abstract truncated: bool
    abstract raw_url: string

/// The previous REPL saved its gists as fable-repl.fs, fable-repl.html and fable-repl.css.
let private openGist (id: string) : JS.Promise<Shared> =
    promise {
        let! response = fetch $"https://api.github.com/gists/%s{id}"

        if response.status = 404. then
            failwith (Language.t.GistNotFound id)
        elif not response.ok then
            failwith (Language.t.GistUnavailable id (int response.status))

        let! gist = response.json ()

        let files: GistFile[] = JS.Constructors.Object.values (gist?files) |> unbox

        let find (name: string) (extensions: string list) =
            files
            |> Array.tryFind (fun file -> file.filename = name)
            |> Option.orElse (
                files
                |> Array.tryFind (fun file ->
                    extensions
                    |> List.exists (fun extension -> file.filename.EndsWith extension)
                )
            )

        let read (file: GistFile) : JS.Promise<string> =
            if file.truncated then
                promise {
                    let! raw = fetch file.raw_url
                    return! raw.text ()
                }
            else
                Promise.lift file.content

        match find "fable-repl.fs" [ ".fs"; ".fsx" ] with
        | None -> return failwith (Language.t.GistHasNoFSharp id)
        | Some source ->
            let! code = read source

            let! html =
                match find "fable-repl.html" [ ".html" ] with
                | Some file -> read file |> Promise.map Some
                | None -> Promise.lift None

            let! css =
                match find "fable-repl.css" [ ".css" ] with
                | Some file -> read file
                | None -> Promise.lift ""

            return
                {
                    Code = code
                    Html = html |> Option.filter (fun html -> html.Trim() <> "")
                    Css = css
                    Libs = None
                    Target = None
                }
    }

let read (hash: string) : JS.Promise<Shared> option =
    match parse hash with
    | NoLink -> None
    | Decoded shared -> Some(Promise.lift shared)
    | Deflated payload -> Some(openDeflated payload)
    | Gist id -> Some(openGist id)
    | Unreadable reason -> Some(Promise.reject (exn reason))
