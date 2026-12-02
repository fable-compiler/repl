
import { Record } from "../../../../repl/fable-library-js/Types.js";
import { record_type, string_type } from "../../../../repl/fable-library-js/Reflection.js";

export class FragmentProps extends Record {
    constructor(key) {
        super();
        this.key = key;
    }
}

export function FragmentProps_$reflection() {
    return record_type("Fable.React.FragmentProps", [], FragmentProps, () => [["key", string_type]]);
}

