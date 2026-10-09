module RandomUsers

open Fable.Ripple
open Fable.Ripple.Dom
open Thoth.Json.Core
open Thoth.Json.JavaScript
open Glutinum.Web
open type Glutinum.Web.Exports

type Person =
    {
        /// The API's own id for the person. Email can repeat, so it is the wrong key.
        Id: string
        Name: string
        Email: string
        Picture: string
        Location: string
    }

let person =
    Decode.object (fun get ->
        {
            Id =
                get.Required.At
                    [
                        "login"
                        "uuid"
                    ]
                    Decode.string
            Name =
                get.Required.At
                    [
                        "name"
                        "first"
                    ]
                    Decode.string
                + " "
                + get.Required.At
                    [
                        "name"
                        "last"
                    ]
                    Decode.string
            Email = get.Required.Field "email" Decode.string
            Picture =
                get.Required.At
                    [
                        "picture"
                        "medium"
                    ]
                    Decode.string
            Location =
                get.Required.At
                    [
                        "location"
                        "city"
                    ]
                    Decode.string
                + ", "
                + get.Required.At
                    [
                        "location"
                        "country"
                    ]
                    Decode.string
        }
    )

let people = Decode.field "results" (Decode.list person)

let users = Var.create List.empty<Person>
let isLoading = Var.create false
let problem = Var.create ""

let load () =
    promise {
        isLoading.Set true
        problem.Set ""

        // try/with around the whole thing: without it a failed request would leave isLoading
        // true for good, and the Refresh button disabled with it.
        try
            let! response =
                fetch "https://randomuser.me/api/?results=6&nat=gb,fr,us"

            let! text = response.text ()

            match Decode.fromString people text with
            | Ok found -> users.Set found
            // Thoth says which field it could not read and what it found instead, which is
            // the whole reason to decode rather than cast.
            | Error error -> problem.Set error
        with error ->
            problem.Set error.Message

        isLoading.Set false
    }
    |> Promise.start

let card (user: Person) =
    Html.li
        [
            attr.className "card"

            Html.img
                [
                    attr.className "card__avatar"
                    attr.src user.Picture
                ]

            Html.div
                [
                    attr.className "card__body"
                    Html.p
                        [
                            attr.className "card__name"
                            Html.text user.Name
                        ]
                    Html.p
                        [
                            attr.className "card__meta"
                            Html.text user.Location
                        ]
                    Html.p
                        [
                            attr.className "card__meta"
                            Html.text user.Email
                        ]
                ]
        ]

let view () =
    Html.div
        [
            attr.className "people"

            Html.header
                [
                    attr.className "people__header"

                    Html.h1
                        [
                            attr.className "people__title"
                            Html.text "Random users"
                        ]

                    Html.button
                        [
                            attr.className "people__refresh"
                            attr.disabled isLoading
                            on.click (fun _ -> load ())

                            Html.text (
                                isLoading
                                |> Signal.map (fun loading ->
                                    if loading then
                                        "Loading"
                                    else
                                        "Refresh"
                                )
                            )
                        ]
                ]

            Html.show (
                problem |> Signal.map (fun text -> text <> ""),
                fun () ->
                    Html.p
                        [
                            attr.className "people__problem"
                            Html.text problem
                        ]
            )

            Html.ul
                [
                    attr.className "people__list"

                    Html.each (
                        users |> Signal.map Array.ofList,
                        (fun user -> user.Id),
                        card
                    )
                ]
        ]

load ()
Html.mount "app" view |> ignore
