[<RequireQualifiedAccess>]
module Icons

open Fable.Ripple.Dom

let private svg (body: string) =
    Html.i
        [
            attr.className c.icon
            attr.prop (
                "innerHTML",
                $"""<svg xmlns="http://www.w3.org/2000/svg"
                        viewBox="0 0 24 24"
                        fill="none"
                        stroke="currentColor"
                        stroke-width="2"
                        stroke-linecap="round"
                        stroke-linejoin="round"
                        aria-hidden="true">%s{body}</svg>"""
            )
        ]

let computer () =
    svg
        """
    <rect x="2.6" y="4" width="18.8" height="12.4" rx="1.6"/>
    <path d="M8.6 20h6.8M12 16.4V20"/>
"""

let sun () =
    svg
        """<circle cx="12" cy="12" r="4.1"/>
        <path d="M12 2.7v2M12 19.3v2M2.7 12h2M19.3 12h2M5.5 5.5l1.4 1.4M17.1 17.1l1.4 1.4M18.5 5.5l-1.4 1.4M6.9 17.1l-1.4 1.4"/>"""

let moon () =
    svg
        """<path d="M20.25 14.4A8.7 8.7 0 0 1 9.6 3.75a8.7 8.7 0 1 0 10.65 10.65Z"/>"""

let play () =
    svg """<path d="M7 4l13 8-13 8Z" fill="currentColor"/>"""

let command () =
    svg
        """<path d="M8.5 8.5h7v7h-7Z"/>
        <path d="M8.5 8.5H6.25a2.25 2.25 0 1 1 2.25-2.25Z"/>
        <path d="M15.5 8.5h2.25a2.25 2.25 0 1 0-2.25-2.25Z"/>
        <path d="M8.5 15.5H6.25a2.25 2.25 0 1 0 2.25 2.25Z"/>
        <path d="M15.5 15.5h2.25a2.25 2.25 0 1 1-2.25 2.25Z"/>"""

let keyboard () =
    svg
        """<rect x="2.4" y="5.4" width="19.2" height="13.2" rx="2"/>
        <path d="M6.4 9.4h.01M10 9.4h.01M13.6 9.4h.01M17.2 9.4h.01M6.4 12.6h.01M10 12.6h.01M13.6 12.6h.01M17.2 12.6h.01M8.2 15.8h7.6"/>"""

let shift () =
    svg """<path d="M12 3.6 19.2 10.8h-3.6v8.4H8.4v-8.4H4.8Z"/>"""

let tab () =
    svg
        """<path d="M3.6 12h11.4"/>
        <path d="M11.4 8.4 15 12l-3.6 3.6"/>
        <path d="M19.2 6v12"/>"""

let enter () =
    svg
        """<path d="M20 5v6a3 3 0 0 1-3 3H5"/>
        <path d="M9 10l-4 4 4 4"/>"""

let chevronDown () = svg """<path d="M6 9L12 15L18 9"/>"""

let expandAll () =
    svg
        """<path d="M8 8l4-4 4 4"/>
        <path d="M8 16l4 4 4-4"/>"""

let collapseAll () =
    svg
        """<path d="M8 4l4 4 4-4"/>
        <path d="M8 20l4-4 4 4"/>"""

let chevronLeft () = svg """<path d="M15 18l-6-6 6-6"/>"""

let chevronRight () = svg """<path d="M9 18l6-6-6-6"/>"""

let cross () =
    svg """<path d="M18 6L6 18M6 6L18 18"/>"""

let books () =
    svg
        """
<path d="M4.2 5.04c2.64-1.2 5.16-1.2 7.8 0.72 2.64-1.92 5.16-1.92 7.8-0.72v12.48c-2.64-1.2-5.16-1.2-7.8 0.72-2.64-1.92-5.16-1.92-7.8-0.72z"/>
<path d="M12 5.76v12.48"/>
    """

let settings () =
    svg
        """
<path d="M4.8 7.2h14.4M4.8 12h14.4M4.8 16.8h14.4"/>
<circle cx="9.6" cy="7.2" r="2.52" fill="var(--surface)"/>
<circle cx="15.6" cy="12" r="2.52" fill="var(--surface)"/>
<circle cx="8.4" cy="16.8" r="2.52" fill="var(--surface)"/>
    """

let stats () =
    svg
        """
<path d="M4.8 19.2V10.8M10.44 19.2V4.8M15.96 19.2v-6M20.4 19.2H3.6"/>
    """

let packages () =
    svg
        """
<path d="M12 3.6 20.4 8.4v7.2L12 20.4 3.6 15.6V8.4z"/>
<path d="M3.6 8.4 12 13.2l8.4-4.8M12 13.2v7.2"/>
"""

let info () =
    svg
        """
<circle cx="12" cy="12" r="8.4"/>
<path d="M12 10.8v5.4M12 7.92v1.08"/>
"""

let issue () =
    svg
        """<circle cx="12" cy="12" r="9"/>
        <path d="M12 7.5v5.5M12 16.5h.01"/>"""
