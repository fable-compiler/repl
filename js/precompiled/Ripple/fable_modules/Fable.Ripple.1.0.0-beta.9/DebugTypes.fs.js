
import { Record } from "../../../../repl/fable-library-js/Types.js";
import { array_type, record_type, float64_type, string_type, bool_type, enum_type, int32_type } from "../../../../repl/fable-library-js/Reflection.js";

/**
 * `source`, `computed` or `effect`.
 */
export function DebugNodeKindModule_name(kind) {
    switch (kind) {
        case 0:
            return "source";
        case 1:
            return "computed";
        default:
            return "effect";
    }
}

/**
 * One step of an update, in the order it completed.
 */
export class DebugStep extends Record {
    constructor(Order, Kind, NodeId, CauseId, WriterId, Changed, Before, After, Duration, Depth, Location) {
        super();
        this.Order = (Order | 0);
        this.Kind = Kind;
        this.NodeId = (NodeId | 0);
        this.CauseId = (CauseId | 0);
        this.WriterId = (WriterId | 0);
        this.Changed = Changed;
        this.Before = Before;
        this.After = After;
        this.Duration = Duration;
        this.Depth = (Depth | 0);
        this.Location = Location;
    }
}

export function DebugStep_$reflection() {
    return record_type("Fable.Ripple.DebugStep", [], DebugStep, () => [["Order", int32_type], ["Kind", enum_type("Fable.Ripple.DebugStepKind", int32_type, [["Write", 0], ["Evaluate", 1], ["Run", 2]])], ["NodeId", int32_type], ["CauseId", int32_type], ["WriterId", int32_type], ["Changed", bool_type], ["Before", string_type], ["After", string_type], ["Duration", float64_type], ["Depth", int32_type], ["Location", string_type]]);
}

/**
 * Everything that happened between a cause and the moment the graph settled. A
 * snapshot: it does not change once the update has settled.
 */
export class DebugUpdate extends Record {
    constructor(Id, Task, Trigger, TriggerLocation, IsMount, Started, Duration, Steps, Dropped, Created, Disposed, ScopesCreated, ScopesDisposed) {
        super();
        this.Id = (Id | 0);
        this.Task = (Task | 0);
        this.Trigger = Trigger;
        this.TriggerLocation = TriggerLocation;
        this.IsMount = IsMount;
        this.Started = Started;
        this.Duration = Duration;
        this.Steps = Steps;
        this.Dropped = (Dropped | 0);
        this.Created = Created;
        this.Disposed = Disposed;
        this.ScopesCreated = (ScopesCreated | 0);
        this.ScopesDisposed = (ScopesDisposed | 0);
    }
}

export function DebugUpdate_$reflection() {
    return record_type("Fable.Ripple.DebugUpdate", [], DebugUpdate, () => [["Id", int32_type], ["Task", int32_type], ["Trigger", string_type], ["TriggerLocation", string_type], ["IsMount", bool_type], ["Started", float64_type], ["Duration", float64_type], ["Steps", array_type(DebugStep_$reflection())], ["Dropped", int32_type], ["Created", array_type(int32_type)], ["Disposed", array_type(int32_type)], ["ScopesCreated", int32_type], ["ScopesDisposed", int32_type]]);
}

