
import { StrictMode, createElement } from "react";
import { defaultOf } from "../../../../../repl/fable-library-js/Util.js";

/**
 * Highlights potential problems in an application by enabling additional checks
 * and warnings for descendants. As well as double rendering function components.
 * 
 * This *does not do anything* in production mode. You do not need to hide it
 * with compiler directives.
 */
export function React_StrictMode_701EED78(children) {
    return createElement(StrictMode, defaultOf(), ...children);
}

