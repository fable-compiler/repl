module ElmishRandomUsers

open Elmish
open Elmish.React
open Feliz
open Thoth.Json.Core
open Thoth.Json.JavaScript
open Glutinum.Web
open type Glutinum.Web.Exports

type Person =
    {
        Id: string
        Name: string
        Email: string
        Picture: string
        Location: string
    }

module Person =

    let private fullName =
        Decode.object (fun get ->
            get.Required.Field "first" Decode.string
            + " "
            + get.Required.Field "last" Decode.string
        )

    let private place =
        Decode.object (fun get ->
            get.Required.Field "city" Decode.string
            + ", "
            + get.Required.Field "country" Decode.string
        )

    let decoder =
        Decode.object (fun get ->
            {
                Id =
                    get.Required.Field
                        "login"
                        (Decode.field "uuid" Decode.string)
                Name = get.Required.Field "name" fullName
                Email = get.Required.Field "email" Decode.string
                Picture =
                    get.Required.Field
                        "picture"
                        (Decode.field "medium" Decode.string)
                Location = get.Required.Field "location" place
            }
        )

type Model =
    | Loading
    | Loaded of Person list
    | Failed of string

type Msg =
    | Load
    | Received of Result<Person list, string>
    | RequestFailed of exn

let fetchPeople () =
    promise {
        let! response =
            fetch "https://randomuser.me/api/?results=6&nat=gb,fr,us"

        let! text = response.text ()

        return
            Decode.fromString
                (Decode.field "results" (Decode.list Person.decoder))
                text
    }

// Cmd.OfPromise.either runs the promise and dispatches one message on success, another on failure.
let load = Cmd.OfPromise.either fetchPeople () Received RequestFailed

let init () = Loading, load

let update msg (_: Model) =
    match msg with
    | Load -> Loading, load
    | Received(Ok people) -> Loaded people, Cmd.none
    | Received(Error error) -> Failed error, Cmd.none
    | RequestFailed error -> Failed error.Message, Cmd.none

let card (user: Person) =
    Html.li
        [
            prop.key user.Id
            prop.className "card"
            prop.children
                [
                    Html.img
                        [
                            prop.className "card__avatar"
                            prop.src user.Picture
                            prop.alt user.Name
                        ]
                    Html.div
                        [
                            prop.className "card__body"
                            prop.children
                                [
                                    Html.p
                                        [
                                            prop.className "card__name"
                                            prop.text user.Name
                                        ]
                                    Html.p
                                        [
                                            prop.className "card__meta"
                                            prop.text user.Location
                                        ]
                                    Html.p
                                        [
                                            prop.className "card__meta"
                                            prop.text user.Email
                                        ]
                                ]
                        ]
                ]
        ]

let view model dispatch =
    let isLoading = model = Loading

    Html.div
        [
            prop.className "people"
            prop.children
                [
                    Html.header
                        [
                            prop.className "people__header"
                            prop.children
                                [
                                    Html.h1
                                        [
                                            prop.className "people__title"
                                            prop.text "Random users"
                                        ]
                                    Html.button
                                        [
                                            prop.className "people__refresh"
                                            prop.disabled isLoading
                                            prop.onClick (fun _ ->
                                                dispatch Load
                                            )
                                            prop.text (
                                                if isLoading then
                                                    "Loading"
                                                else
                                                    "Refresh"
                                            )
                                        ]
                                ]
                        ]

                    match model with
                    | Loading -> Html.none
                    | Failed error ->
                        Html.p
                            [
                                prop.className "people__problem"
                                prop.text error
                            ]
                    | Loaded people ->
                        Html.ul
                            [
                                prop.className "people__list"
                                prop.children (List.map card people)
                            ]
                ]
        ]

Program.mkProgram init update view
|> Program.withReactSynchronous "app"
|> Program.run
