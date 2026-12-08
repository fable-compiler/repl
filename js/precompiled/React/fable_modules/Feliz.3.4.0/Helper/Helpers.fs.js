
import { value } from "../../../../../repl/fable-library-js/Option.js";
import { disposeSafe } from "../../../../../repl/fable-library-js/Util.js";

export function Helpers_optDispose(disposeOption) {
    return {
        Dispose() {
            const option_1 = disposeOption;
            if (option_1 != null) {
                let copyOfStruct = value(option_1);
                disposeSafe(copyOfStruct);
            }
        },
    };
}

export function Interop_setKeyOnObj(withKey, props) {
    if (withKey == null) {
        return props;
    }
    else {
        const f = withKey;
        props.key = f(props);
        return props;
    }
}

