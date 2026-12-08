
import { equals, structuralHash, defaultOf } from "../../../../../repl/fable-library-js/Util.js";
import { class_type } from "../../../../../repl/fable-library-js/Reflection.js";
import { Operators_IsNull } from "../../../../../repl/fable-library-js/FSharp.Core.js";
import { setItem, item } from "../../../../../repl/fable-library-js/Array.js";

/**
 * Map keyed by F# equality. Primitive keys live in a JS `Map`; object keys are
 * bucketed by structural hash and compared with structural equality.
 */
export class KeyMap$2 {
    constructor() {
        this.direct = (new Map());
        this.buckets = defaultOf();
    }
}

export function KeyMap$2_$reflection(gen0, gen1) {
    return class_type("Fable.Ripple.Internal.KeyMap`2", [gen0, gen1], KeyMap$2);
}

export function KeyMap$2_$ctor() {
    return new KeyMap$2();
}

/**
 * The value for `k`, or `null`/default when absent.
 */
export function KeyMap$2__Get_2B595(_, k) {
    if (KeyMap$2__isObject_2B595(_, k)) {
        const b = KeyMap$2__bucketOf(_, k, false);
        if (Operators_IsNull(b)) {
            return defaultOf();
        }
        else {
            const matchValue = KeyMap$2__indexIn(_, b, k) | 0;
            if (matchValue === -1) {
                return defaultOf();
            }
            else {
                return item(matchValue, b)[1];
            }
        }
    }
    else {
        return _.direct.get(k);
    }
}

export function KeyMap$2__Set_5BDDA1(_, k, v) {
    if (KeyMap$2__isObject_2B595(_, k)) {
        const b = KeyMap$2__bucketOf(_, k, true);
        const matchValue = KeyMap$2__indexIn(_, b, k) | 0;
        if (matchValue === -1) {
            void (b.push([k, v]));
        }
        else {
            setItem(b, matchValue, [k, v]);
        }
    }
    else {
        _.direct.set(k, v);
    }
}

export function KeyMap$2__Delete_2B595(_, k) {
    if (KeyMap$2__isObject_2B595(_, k)) {
        if (!Operators_IsNull(_.buckets)) {
            const h = structuralHash(k) | 0;
            const b = _.buckets.get(h);
            if (!Operators_IsNull(b)) {
                const matchValue = KeyMap$2__indexIn(_, b, k) | 0;
                if (matchValue === -1) {
                }
                else if (b.length === 1) {
                    _.buckets.delete(h);
                }
                else {
                    b.splice(matchValue, 1);
                }
            }
        }
    }
    else {
        _.direct.delete(k);
    }
}

export function KeyMap$2__Clear(_) {
    _.direct.clear();
    if (!Operators_IsNull(_.buckets)) {
        _.buckets.clear();
    }
}

/**
 * Number of entries.
 */
export function KeyMap$2__get_Count(_) {
    let n = _.direct.size;
    if (!Operators_IsNull(_.buckets)) {
        _.buckets.forEach((b, _arg, _arg_1) => {
            n = ((n + b.length) | 0);
        });
    }
    return n | 0;
}

export function KeyMap$2__isObject_2B595(this$, k) {
    if ((typeof k) === "object") {
        return !Operators_IsNull(k);
    }
    else {
        return false;
    }
}

export function KeyMap$2__indexIn(this$, bucket, k) {
    let i = bucket.length - 1;
    while ((i >= 0) && !equals(item(i, bucket)[0], k)) {
        i = ((i - 1) | 0);
    }
    return i | 0;
}

export function KeyMap$2__bucketOf(this$, k, create) {
    if (Operators_IsNull(this$.buckets)) {
        if (create) {
            this$.buckets = (new Map());
        }
    }
    if (Operators_IsNull(this$.buckets)) {
        return defaultOf();
    }
    else {
        const h = structuralHash(k) | 0;
        const b = this$.buckets.get(h);
        if (Operators_IsNull(b) && create) {
            const b_1 = [];
            this$.buckets.set(h, b_1);
            return b_1;
        }
        else {
            return b;
        }
    }
}

