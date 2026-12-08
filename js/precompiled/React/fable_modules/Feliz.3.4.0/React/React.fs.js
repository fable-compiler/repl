
import { filter, tryPick } from "../../../../../repl/fable-library-js/List.js";
import { value as value_1, some } from "../../../../../repl/fable-library-js/Option.js";
import { defaultOf, createObj } from "../../../../../repl/fable-library-js/Util.js";
import { StrictMode, createElement } from "react";

/**
 * Creates an element from `(key, value)` props. A `children` entry is passed as separate children
 * arguments, the same way `Html.*` elements do it.
 */
export function ReactInternal_createElementFromPropList(type, props) {
    const children = tryPick((tupledArg) => {
        if (tupledArg[0] === "children") {
            return some(tupledArg[1]);
        }
        else {
            return undefined;
        }
    }, props);
    const props_1 = createObj(filter((tupledArg_1) => (tupledArg_1[0] !== "children"), props));
    if (children == null) {
        return createElement(type, props_1);
    }
    else {
        return createElement(type, props_1, ...value_1(children));
    }
}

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

