
import { value as value_1 } from "../../../../repl/fable-library-js/Option.js";
import { class_type } from "../../../../repl/fable-library-js/Reflection.js";
import { disposeSafe, getEnumerator } from "../../../../repl/fable-library-js/Util.js";
import { Operators_IsNull } from "../../../../repl/fable-library-js/FSharp.Core.js";

/**
 * Creates AsyncIterable. See https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Statements/for-await...of#specifications
 */
export function create(onNext) {
    return {
    [Symbol.asyncIterator]() {
        return {
            next: (() => {
        const pr = onNext();
        return pr.then((_arg) => {
            if (_arg == null) {
                return {
                    done: true,
                };
            }
            else {
                return {
                    value: value_1(_arg),
                    done: false,
                };
            }
        });
    }),
            return: (() => ({
        done: true,
    }))
        }
    }
};
}

/**
 * Creates AsyncIterable with a cleaning function for cancellation (JS caller invokes `break` or `return` during iteration)
 */
export function createCancellable(onCancel, onNext) {
    return {
    [Symbol.asyncIterator]() {
        return {
            next: (() => {
        const pr = onNext();
        return pr.then((_arg) => {
            if (_arg == null) {
                return {
                    done: true,
                };
            }
            else {
                return {
                    value: value_1(_arg),
                    done: false,
                };
            }
        });
    }),
            return: (() => {
        onCancel();
        return {
            done: true,
        };
    })
        }
    }
};
}

export class CancellationToken {
    constructor() {
    }
}

export function CancellationToken_$reflection() {
    return class_type("AsyncIterable.CancellationToken", undefined, CancellationToken);
}

export function CancellationToken_$ctor() {
    return new CancellationToken();
}

export function CancellationToken__Cancel(this$) {
    throw this$;
}

/**
 * Iterates AsyncIterable. See https://developer.mozilla.org/en-US/docs/Web/JavaScript/Reference/Statements/for-await...of
 */
export function iter(action, iterable) {
    const token = CancellationToken_$ctor();
    return (async () => {
    for await (const value of iterable) {
        try {
            action(token, value)
        } catch (err) {
            if (err instanceof token.constructor) {
                break;
            }
            throw(err);
        }
    }
})();
}

const runGenerator = async function* (generator) { const computation = generator(); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } };

const bindGenerator = async function* (p, binder) { const computation = binder(await p); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } };

const combineGenerator = async function* (first, second) { { const computation = first; if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } { const computation = second(); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } };

const whileGenerator = async function* (guard, body) { while (guard()) { const computation = body(); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } };

const forGenerator = async function* (source, body) { for await (const item of source) { const computation = body(item); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } };

const tryWithGenerator = async function* (body, handler) { try { const computation = body(); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } catch (error) { const computation = handler(error); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } };

const tryFinallyGenerator = async function* (body, compensation) { try { const computation = body(); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } finally { compensation(); } };

const arrayForGenerator = async function* (source, body) { for (let index = 0; index < source.length; index++) { const computation = body(source[index]); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } };

function enumerate(source) {
    return getEnumerator(source);
}

function moveNext(enumerator) {
    return enumerator["System.Collections.IEnumerator.MoveNext"]();
}

function current(enumerator) {
    return enumerator["System.Collections.Generic.IEnumerator`1.get_Current"]();
}

function dispose(enumerator) {
    disposeSafe(enumerator);
}

const seqForGenerator = async function* (source, body) { const enumerator = (enumerate)(source); try { while ((moveNext)(enumerator)) { const computation = body((current)(enumerator)); if (Array.isArray(computation)) { for (let i = 0; i < computation.length; i++) { yield computation[i]; } } else { yield* computation; } } } finally { ((enumerator_2) => {
    dispose(enumerator_2);
})(enumerator); } };

function isNativeArray(source) {
    return Array.isArray(source) || ArrayBuffer.isView(source);
}

/**
 * A builder to provide AsyncIterable Computation Expression support.
 * 
 * The CE is available via <c>asyncIterable { ... }</c>
 * <example>
 * <code lang="fsharp">
 * let numbers (count : int) =
 * asyncIterable {
 * for i in 1 .. count do
 * do! Promise.sleep 100
 * yield i
 * }
 * </code>
 * </example>
 */
export class AsyncIterableBuilder {
    constructor() {
    }
}

export function AsyncIterableBuilder_$reflection() {
    return class_type("AsyncIterable.AsyncIterableBuilder", undefined, AsyncIterableBuilder);
}

export function AsyncIterableBuilder_$ctor() {
    return new AsyncIterableBuilder();
}

export function AsyncIterableBuilder__Run_304D2B5B(_, generator) {
    return ({ [Symbol.asyncIterator]: () => runGenerator(generator) });
}

export function AsyncIterableBuilder__Bind_4880EA69(_, p, binder) {
    return bindGenerator(p, binder);
}

export function AsyncIterableBuilder__Combine_596DBD0A(_, first, second) {
    return combineGenerator(first, second);
}

export function AsyncIterableBuilder__While_Z453755E5(_, guard, body) {
    return whileGenerator(guard, body);
}

export function AsyncIterableBuilder__For_Z3203CCD0(_, source, body) {
    return forGenerator(source, body);
}

export function AsyncIterableBuilder__For_45DB274E(_, source, body) {
    if (isNativeArray(source)) {
        return arrayForGenerator(source, body);
    }
    else {
        return seqForGenerator(source, body);
    }
}

export function AsyncIterableBuilder__TryWith_Z7F9E483B(_, body, handler) {
    return tryWithGenerator(body, handler);
}

export function AsyncIterableBuilder__TryFinally_3A9F2ED(_, body, compensation) {
    return tryFinallyGenerator(body, compensation);
}

export function AsyncIterableBuilder__Using_21311EA7(this$, resource, binder) {
    return AsyncIterableBuilder__TryFinally_3A9F2ED(this$, () => binder(resource), () => {
        if (!Operators_IsNull(resource)) {
            let copyOfStruct = resource;
            disposeSafe(copyOfStruct);
        }
    });
}

