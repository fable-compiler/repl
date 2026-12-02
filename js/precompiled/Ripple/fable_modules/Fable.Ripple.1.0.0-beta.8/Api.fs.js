
import { defaultOf, equals as equals_1 } from "../../../../repl/fable-library-js/Util.js";
import { Effect_$ctor_3A5B6456, Var$1_$ctor_Z4606F8CC } from "./Types.fs.js";
import { untracked, updateIfNecessary, probe } from "./Internal/Tracking.fs.js";
import { Context_get, Context_current, ReactiveNode__set_State_Z12CE0414 } from "./ReactiveNode.fs.js";
import { item } from "../../../../repl/fable-library-js/Array.js";
import { observerCount, addObserver, addSource } from "./Internal/Graph.fs.js";
import { batch } from "./Internal/Scheduler.fs.js";
import { ScopeModule_onCleanup, ScopeModule_root } from "./Internal/Scope.fs.js";

function Var_defaultEquals(a, b) {
    return equals_1(a, b);
}

/**
 * Create a writable source with a custom cutoff equality (a write is
 * a no-op when the new value is <paramref name="equals" /> the old).
 */
export function Var_createWith(equals, initial) {
    return Var$1_$ctor_Z4606F8CC(initial, undefined, equals);
}

/**
 * Create a writable source (structural equality).
 */
export function Var_create(initial) {
    return Var_createWith(Var_defaultEquals, initial);
}

function Signal_defaultEquals(a, b) {
    return equals_1(a, b);
}

/**
 * Reference equality, to opt a signal out of the default structural compare.
 */
export function Signal_referenceEquals(a, b) {
    return a === b;
}

/**
 * A signal that never changes.
 */
export function Signal_constant(value) {
    return Var$1_$ctor_Z4606F8CC(value, () => value, Signal_defaultEquals);
}

/**
 * Create a cached derived signal with a custom cutoff equality.
 */
export function Signal_computedWith(equals, f) {
    return Var$1_$ctor_Z4606F8CC(defaultOf(), f, equals);
}

/**
 * Create a cached derived signal from an auto-tracked computation.
 */
export function Signal_computed(f) {
    return Signal_computedWith(Signal_defaultEquals, f);
}

/**
 * Map with a custom equality on the result. Accepts a source or derived signal.
 */
export function Signal_mapWith(equals, f, a) {
    return Signal_computedWith(equals, () => f(a.Value));
}

/**
 * Derive a signal by mapping one signal (structural equality).
 */
export function Signal_map(f, a) {
    return Signal_computed(() => f(a.Value));
}

/**
 * Combine two signals with a custom equality on the result.
 */
export function Signal_map2With(equals, f, a, b) {
    return Signal_computedWith(equals, () => f(a.Value, b.Value));
}

/**
 * Derive a signal by combining two signals (applicative, static deps).
 */
export function Signal_map2(f, a, b) {
    return Signal_computed(() => f(a.Value, b.Value));
}

/**
 * Derive a signal by combining three signals.
 */
export function Signal_map3(f, a, b, c) {
    return Signal_computed(() => f(a.Value, b.Value, c.Value));
}

/**
 * Derive a signal whose dependency is chosen dynamically (monadic).
 */
export function Signal_bind(f, a) {
    return Signal_computed(() => f(a.Value).Value);
}

/**
 * Run `fn` now and re-run it whenever a signal it reads changes. The effect
 * lives as long as the enclosing scope; there is no handle to dispose it earlier.
 * A body that reads no signal on its first run is not kept.
 */
export function Signal_autorun(fn) {
    const matchValue = probe(fn);
    if (matchValue != null) {
        const sources = matchValue;
        const eff = Effect_$ctor_3A5B6456(fn);
        ReactiveNode__set_State_Z12CE0414(eff, 0);
        for (let i = 0; i <= (sources.length - 1); i++) {
            const s = item(i, sources);
            addSource(eff, s);
            addObserver(s, eff);
        }
    }
}

/**
 * Run `fn` now and re-run it whenever a signal it reads changes.
 */
export function Signal_effect(fn) {
    const eff = Effect_$ctor_3A5B6456(fn);
    updateIfNecessary(eff);
    return eff;
}

/**
 * Run `handler` now with the current value and again on every change.
 */
export function Signal_subscribe(handler, s) {
    return Signal_effect(() => {
        handler(s.Value);
    });
}

/**
 * Coalesce multiple writes into a single flush.
 */
export function Signal_batch(fn) {
    batch(fn);
}

/**
 * Run `fn` without registering any of its reads as dependencies.
 */
export function Signal_untracked(fn) {
    return untracked(fn);
}

/**
 * Run `fn` inside a fresh scope; disposing the returned handle tears it down.
 */
export function Signal_root(fn) {
    return ScopeModule_root(fn);
}

/**
 * Register a cleanup callback with the current scope.
 */
export function Signal_onCleanup(fn) {
    ScopeModule_onCleanup(fn);
}

/**
 * The ambient context, see `withContext`. `null` outside one.
 */
export function Signal_context() {
    return Context_current();
}

/**
 * Set the ambient context. Pair with a read of `context ()` to restore it;
 * `withContext` does that for a function.
 */
export function Signal_setContext(value) {
    Context_current(value);
}

/**
 * Run `fn` with `value` as the ambient context. Every effect and computed
 * created inside captures it and runs under it again when it re-evaluates.
 */
export function Signal_withContext(value, fn) {
    const prev = Context_get();
    Context_current(value);
    try {
        return fn();
    }
    finally {
        Context_current(prev);
    }
}

/**
 * Number of live observers of a signal. Diagnostic.
 */
export function Signal_observerCount(s) {
    return observerCount(s) | 0;
}

