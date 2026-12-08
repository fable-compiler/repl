
import { noteDeadObserver, noteDeadReader, releaseSweeps, holdSweeps } from "./Graph.fs.js";
import { class_type } from "../../../../../repl/fable-library-js/Reflection.js";
import { setItem, item } from "../../../../../repl/fable-library-js/Array.js";
import { disposeSafe, defaultOf, clear } from "../../../../../repl/fable-library-js/Util.js";
import { value } from "../../../../../repl/fable-library-js/Option.js";
import { Owner_setOwned, ReactiveNode__set_Flags_Z524259A4, ReactiveNode__get_Fn, Owner_getOwned, ReactiveNode__set_NextOwned_Z46457FEC, ReactiveNode__set_Fn_4E60E31B, ReactiveNode__set_Queued_Z1FBCCD16, ReactiveNode__set_State_Z12CE0414, ReactiveNode__set_RestSources_6EF2C44D, ReactiveNode__set_FirstSource_Z46457FEC, ReactiveNode__get_RestSources, ReactiveNode__get_Disposed, ReactiveNode__get_FirstSource, ReactiveNode__get_NextOwned, ReactiveNode__get_Flags, Owner_disposeOwned, ReactiveNode__set_Disposed_Z1FBCCD16 } from "../ReactiveNode.fs.js";
import { untracked, ownerNode } from "./Tracking.fs.js";
import { Operators_IsNull } from "../../../../../repl/fable-library-js/FSharp.Core.js";
import { max } from "../../../../../repl/fable-library-js/Double.js";

/**
 * Everything created inside one dynamic region - a component, a list row - so
 * it can be torn down as a unit. No weak references: disposal is explicit and deterministic.
 */
export class Scope {
    constructor() {
        this["First@"] = undefined;
        this["Cleanups@"] = undefined;
        this["Children@"] = undefined;
        this["Disposed@"] = false;
        this["CompactAt@"] = 8;
    }
    Dispose() {
        const this$ = this;
        if (!Scope__get_Disposed(this$)) {
            holdSweeps();
            try {
                Scope__TearDown(this$);
            }
            finally {
                releaseSweeps();
            }
        }
    }
}

export function Scope_$reflection() {
    return class_type("Fable.Ripple.Internal.Scope", undefined, Scope);
}

export function Scope_$ctor() {
    return new Scope();
}

/**
 * The computeds and effects registered with this scope, unlinked from
 * their sources on teardown.
 */
export function Scope__get_First(__) {
    return __["First@"];
}

/**
 * The computeds and effects registered with this scope, unlinked from
 * their sources on teardown.
 */
export function Scope__set_First_Z46457FEC(__, v) {
    __["First@"] = v;
}

/**
 * Callbacks from `Signal.onCleanup`, run before the nodes are unlinked.
 */
export function Scope__get_Cleanups(__) {
    return __["Cleanups@"];
}

/**
 * Callbacks from `Signal.onCleanup`, run before the nodes are unlinked.
 */
export function Scope__set_Cleanups_Z24F84585(__, v) {
    __["Cleanups@"] = v;
}

/**
 * Scopes opened inside this one. Disposed first, so teardown runs innermost-out.
 */
export function Scope__get_Children(__) {
    return __["Children@"];
}

/**
 * Scopes opened inside this one. Disposed first, so teardown runs innermost-out.
 */
export function Scope__set_Children_Z761CFBEB(__, v) {
    __["Children@"] = v;
}

/**
 * Set once torn down, so a second `dispose` is a no-op and so a parent can
 * tell a dead child from a live one.
 */
export function Scope__get_Disposed(__) {
    return __["Disposed@"];
}

/**
 * Set once torn down, so a second `dispose` is a no-op and so a parent can
 * tell a dead child from a live one.
 */
export function Scope__set_Disposed_Z1FBCCD16(__, v) {
    __["Disposed@"] = v;
}

/**
 * `Children.Count` at which the next sweep of dead children runs.
 */
export function Scope__get_CompactAt(__) {
    return __["CompactAt@"] | 0;
}

/**
 * `Children.Count` at which the next sweep of dead children runs.
 */
export function Scope__set_CompactAt_Z524259A4(__, v) {
    __["CompactAt@"] = (v | 0);
}

/**
 * The cleanup list, allocated on first registration.
 */
export function Scope__EnsureCleanups(this$) {
    const matchValue = Scope__get_Cleanups(this$);
    if (matchValue == null) {
        const a_1 = [];
        Scope__set_Cleanups_Z24F84585(this$, a_1);
        return a_1;
    }
    else {
        return matchValue;
    }
}

/**
 * The child list, allocated when this scope first nests another.
 */
export function Scope__EnsureChildren(this$) {
    const matchValue = Scope__get_Children(this$);
    if (matchValue == null) {
        const a_1 = [];
        Scope__set_Children_Z761CFBEB(this$, a_1);
        return a_1;
    }
    else {
        return matchValue;
    }
}

function Scope__TearDown(this$) {
    Scope__set_Disposed_Z1FBCCD16(this$, true);
    const option = Scope__get_Children(this$);
    if (option != null) {
        const children = option;
        for (let i = 0; i <= (children.length - 1); i++) {
            Scope__TearDown(item(i, children));
        }
        clear(children);
    }
    const option_1 = Scope__get_Cleanups(this$);
    if (option_1 != null) {
        const cleanups = option_1;
        for (let i_1 = 0; i_1 <= (cleanups.length - 1); i_1++) {
            item(i_1, cleanups)();
        }
        clear(cleanups);
    }
    let cursor = Scope__get_First(this$);
    while (cursor != null) {
        const node = value(cursor);
        ReactiveNode__set_Disposed_Z1FBCCD16(node, true);
        Owner_disposeOwned(node);
        if ((ReactiveNode__get_Flags(node) & 128) !== 0) {
            noteDeadReader();
        }
        cursor = ReactiveNode__get_NextOwned(node);
    }
    cursor = Scope__get_First(this$);
    Scope__set_First_Z46457FEC(this$, undefined);
    while (cursor != null) {
        const node_1 = value(cursor);
        const n = node_1;
        if (0 <= 0) {
            const option_2 = ReactiveNode__get_FirstSource(n);
            if (option_2 != null) {
                const source = option_2;
                if (!ReactiveNode__get_Disposed(source)) {
                    noteDeadObserver(source);
                }
            }
        }
        const option_3 = ReactiveNode__get_RestSources(n);
        if (option_3 != null) {
            const a = option_3;
            const start = ((0 <= 1) ? 0 : (0 - 1)) | 0;
            for (let i_2 = start; i_2 <= (a.length - 1); i_2++) {
                const source = item(i_2, a);
                if (!ReactiveNode__get_Disposed(source)) {
                    noteDeadObserver(source);
                }
            }
        }
        ReactiveNode__set_FirstSource_Z46457FEC(node_1, undefined);
        ReactiveNode__set_RestSources_6EF2C44D(node_1, undefined);
        ReactiveNode__set_State_Z12CE0414(node_1, 0);
        ReactiveNode__set_Queued_Z1FBCCD16(node_1, false);
        ReactiveNode__set_Fn_4E60E31B(node_1, defaultOf());
        cursor = ReactiveNode__get_NextOwned(node_1);
        ReactiveNode__set_NextOwned_Z46457FEC(node_1, undefined);
    }
}

let ScopeModule_currentScope = defaultOf();

let ScopeModule_rootOwner = defaultOf();

function ScopeModule_owner() {
    const r = ownerNode();
    if (Operators_IsNull(r) ? true : (r === ScopeModule_rootOwner)) {
        return ScopeModule_currentScope;
    }
    else if ((ReactiveNode__get_Flags(r) & 256) !== 0) {
        return Owner_getOwned(r);
    }
    else {
        const s = Scope_$ctor();
        if (!((ReactiveNode__get_Flags(r) & 512) !== 0)) {
            const run = ReactiveNode__get_Fn(r);
            ReactiveNode__set_Flags_Z524259A4(r, ReactiveNode__get_Flags(r) | 512);
            ReactiveNode__set_Fn_4E60E31B(r, () => {
                untracked(() => {
                    Owner_disposeOwned(r);
                });
                return run();
            });
        }
        Owner_setOwned(r, s);
        return s;
    }
}

/**
 * Register a node with its owner scope, if any, so it is unlinked when
 * that scope is disposed.
 */
export function ScopeModule_register(node) {
    const s = ScopeModule_owner();
    if (!Operators_IsNull(s)) {
        ReactiveNode__set_NextOwned_Z46457FEC(node, Scope__get_First(s));
        Scope__set_First_Z46457FEC(s, node);
    }
}

/**
 * Register a cleanup callback with the owner scope, if any.
 */
export function ScopeModule_onCleanup(fn) {
    const s = ScopeModule_owner();
    if (!Operators_IsNull(s)) {
        void (Scope__EnsureCleanups(s).push(fn));
    }
}

function ScopeModule_compact(parent, children) {
    let w = 0;
    for (let readIdx = 0; readIdx <= (children.length - 1); readIdx++) {
        const child = item(readIdx, children);
        if (!Scope__get_Disposed(child)) {
            setItem(children, w, child);
            w = ((w + 1) | 0);
        }
    }
    while (children.length > w) {
        children.splice(children.length - 1, 1);
    }
    Scope__set_CompactAt_Z524259A4(parent, max(8, children.length * 2));
}

/**
 * Tear a scope down. Idempotent.
 */
export function ScopeModule_dispose(scope) {
    disposeSafe(scope);
}

/**
 * Run `fn` inside a fresh scope nested under the current one. Returns its
 * result and a disposer that tears the scope down.
 */
export function ScopeModule_root(fn) {
    const prevScope = ScopeModule_currentScope;
    const prevOwner = ScopeModule_rootOwner;
    const r = ownerNode();
    const s = Scope_$ctor();
    if (!Operators_IsNull(prevScope) && (Operators_IsNull(r) ? true : (r === prevOwner))) {
        const p = prevScope;
        const children = Scope__EnsureChildren(p);
        if (children.length >= Scope__get_CompactAt(p)) {
            ScopeModule_compact(p, children);
        }
        void (children.push(s));
    }
    ScopeModule_currentScope = s;
    ScopeModule_rootOwner = r;
    try {
        return [fn(), s];
    }
    finally {
        ScopeModule_currentScope = prevScope;
        ScopeModule_rootOwner = prevOwner;
    }
}

