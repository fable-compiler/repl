
import { Component } from "react";

export const errorBoundaryComponent = class FelizErrorBoundary extends Component {
    constructor(props) {
        super(props);
        this.state = { hasError: false, error: null };
        this.reset = this.reset.bind(this);
    }

    static getDerivedStateFromError(error) {
        return { hasError: true, error: error };
    }

    componentDidCatch(error, info) {
        if (typeof this.props.onError === "function") {
            this.props.onError(error, info);
        }
    }

    componentDidUpdate(prevProps, prevState) {
        // Only reset when the error was already shown in the previous commit, otherwise a
        // resetKeys change that caused the error would immediately reset the boundary again.
        if (this.state.hasError && prevState.hasError && FelizErrorBoundary.keysChanged(prevProps.resetKeys, this.props.resetKeys)) {
            this.reset();
        }
    }

    static keysChanged(previous, next) {
        if (previous === next) {
            return false;
        }
        if (previous == null || next == null || previous.length !== next.length) {
            return true;
        }
        for (let i = 0; i < next.length; i++) {
            if (!Object.is(previous[i], next[i])) {
                return true;
            }
        }
        return false;
    }

    reset() {
        if (typeof this.props.onReset === "function") {
            this.props.onReset();
        }
        this.setState({ hasError: false, error: null });
    }

    render() {
        if (this.state.hasError) {
            const fallback = this.props.fallback;
            if (typeof fallback === "function") {
                return fallback({ error: this.state.error, reset: this.reset });
            }
            return fallback === undefined ? null : fallback;
        }
        return this.props.children === undefined ? null : this.props.children;
    }
};

/**
 * `onError` is a delegate so the JavaScript class can call it as `onError(error, info)`.
 */
export function createProps(fallback, onError, onReset, resetKeys) {
    const props = {};
    props.fallback = fallback;
    const option_1 = onError;
    if (option_1 != null) {
        const onError_1 = option_1;
        props.onError = onError_1;
    }
    const option_3 = onReset;
    if (option_3 != null) {
        const onReset_1 = option_3;
        props.onReset = onReset_1;
    }
    const option_5 = resetKeys;
    if (option_5 != null) {
        const resetKeys_1 = option_5;
        props.resetKeys = resetKeys_1;
    }
    return props;
}

