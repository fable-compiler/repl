
import { item } from "../../../../../repl/fable-library-js/Array.js";
import { addObserver, addSource, truncateSources, unlinkSourcesTail, sourceCount, sourceAt } from "./Graph.fs.js";
import { ReactiveNode_$ctor_73324B86, ReactiveNode__get_RestObservers, ReactiveNode__get_Disposed, ReactiveNode__get_FirstObserver, ReactiveNode__get_Recompute, ReactiveNode__get_EffectFn, ReactiveNode__get_Context, Context_current, Context_get, ReactiveNode__set_State_Z12CE0414, ReactiveNode__get_State } from "../ReactiveNode.fs.js";

let current = undefined;

let currentGets = undefined;

let currentGetsIndex = 0;

/**
 * Record that `current` reads `node`. While reads arrive in the same order
 * as the previous run, just advance the index (no edge mutation); on the
 * first mismatch, collect the new tail into `currentGets`. A read of the
 * source just recorded adds no edge.
 */
export function track(node) {
    if (current != null) {
        const cur = current;
        if (currentGets != null) {
            const gets = currentGets;
            const last = (gets.length > 0) ? item(gets.length - 1, gets) : ((currentGetsIndex > 0) ? sourceAt(cur, currentGetsIndex - 1) : undefined);
            let matchResult;
            if (last != null) {
                if (last === node) {
                    matchResult = 0;
                }
                else {
                    matchResult = 1;
                }
            }
            else {
                matchResult = 1;
            }
            switch (matchResult) {
                case 0: {
                    break;
                }
                case 1: {
                    void (gets.push(node));
                    break;
                }
            }
        }
        else if ((currentGetsIndex > 0) && (sourceAt(cur, currentGetsIndex - 1) === node)) {
        }
        else if ((currentGetsIndex < sourceCount(cur)) && (sourceAt(cur, currentGetsIndex) === node)) {
            currentGetsIndex = ((currentGetsIndex + 1) | 0);
        }
        else {
            const g = [];
            currentGets = g;
            void (g.push(node));
        }
    }
}

/**
 * Bring `node` up to date, recomputing only if a dependency truly changed.
 */
export function updateIfNecessary(node) {
    if (ReactiveNode__get_State(node) === 1) {
        const count = sourceCount(node) | 0;
        let i = 0;
        while ((ReactiveNode__get_State(node) === 1) && (i < count)) {
            updateIfNecessary(sourceAt(node, i));
            i = ((i + 1) | 0);
        }
    }
    if (ReactiveNode__get_State(node) === 2) {
        recompute(node);
    }
    ReactiveNode__set_State_Z12CE0414(node, 0);
}

function recompute(node) {
    let matchValue;
    const prevCurrent = current;
    const prevGets = currentGets;
    const prevIndex = currentGetsIndex | 0;
    const prevContext = Context_get();
    current = node;
    currentGets = undefined;
    currentGetsIndex = 0;
    Context_current(ReactiveNode__get_Context(node));
    let changed = false;
    try {
        changed = ((matchValue = ReactiveNode__get_EffectFn(node), (matchValue == null) ? ReactiveNode__get_Recompute(node)() : ((matchValue(), false))));
        if (currentGets == null) {
            if (sourceCount(node) > currentGetsIndex) {
                unlinkSourcesTail(node, currentGetsIndex);
                truncateSources(node, currentGetsIndex);
            }
        }
        else {
            const gets = currentGets;
            unlinkSourcesTail(node, currentGetsIndex);
            truncateSources(node, currentGetsIndex);
            for (let i = 0; i <= (gets.length - 1); i++) {
                const s = item(i, gets);
                addSource(node, s);
                addObserver(s, node);
            }
        }
    }
    finally {
        current = prevCurrent;
        currentGets = prevGets;
        currentGetsIndex = (prevIndex | 0);
        Context_current(prevContext);
    }
    if (changed) {
        const n = node;
        const option = ReactiveNode__get_FirstObserver(n);
        if (option != null) {
            const o_1 = option;
            if (!ReactiveNode__get_Disposed(o_1)) {
                const o = o_1;
                if (ReactiveNode__get_State(o) < 2) {
                    ReactiveNode__set_State_Z12CE0414(o, 2);
                }
            }
        }
        const option_1 = ReactiveNode__get_RestObservers(n);
        if (option_1 != null) {
            const a = option_1;
            for (let i_1 = 0; i_1 <= (a.length - 1); i_1++) {
                const o_1_1 = item(i_1, a);
                if (!ReactiveNode__get_Disposed(o_1_1)) {
                    const o = o_1_1;
                    if (ReactiveNode__get_State(o) < 2) {
                        ReactiveNode__set_State_Z12CE0414(o, 2);
                    }
                }
            }
        }
    }
}

const probeNode = ReactiveNode_$ctor_73324B86(0, true);

/**
 * Run `fn` once as if it were an effect, and return the sources it read
 * (deduplicated, in read order) without linking them. `ValueNone` when it
 * read nothing.
 */
export function probe(fn) {
    const prevCurrent = current;
    const prevGets = currentGets;
    const prevIndex = currentGetsIndex | 0;
    current = probeNode;
    currentGets = undefined;
    currentGetsIndex = 0;
    try {
        fn();
        return currentGets;
    }
    finally {
        current = prevCurrent;
        currentGets = prevGets;
        currentGetsIndex = (prevIndex | 0);
    }
}

export function untracked(fn) {
    const prev = current;
    current = undefined;
    try {
        return fn();
    }
    finally {
        current = prev;
    }
}

