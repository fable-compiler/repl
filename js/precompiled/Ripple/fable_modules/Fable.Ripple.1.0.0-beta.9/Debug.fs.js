
import { Record } from "../../../../repl/fable-library-js/Types.js";
import { record_type, float64_type, array_type, obj_type, bool_type, string_type, enum_type, int32_type } from "../../../../repl/fable-library-js/Reflection.js";

/**
 * A reactive node, read at the moment `Debug.node` was called.
 */
export class DebugNode extends Record {
    constructor(Id, Kind, Label, IsNamed, Binding, Target, Value, Stale, Sources, Observers, ScopeId, Function$, Site, Location, Runs, Time, CreatedIn, LastUpdate, Missed) {
        super();
        this.Id = (Id | 0);
        this.Kind = Kind;
        this.Label = Label;
        this.IsNamed = IsNamed;
        this.Binding = Binding;
        this.Target = Target;
        this.Value = Value;
        this.Stale = Stale;
        this.Sources = Sources;
        this.Observers = Observers;
        this.ScopeId = (ScopeId | 0);
        this.Function = Function$;
        this.Site = Site;
        this.Location = Location;
        this.Runs = (Runs | 0);
        this.Time = Time;
        this.CreatedIn = (CreatedIn | 0);
        this.LastUpdate = (LastUpdate | 0);
        this.Missed = (Missed | 0);
    }
}

export function DebugNode_$reflection() {
    return record_type("Fable.Ripple.DebugNode", [], DebugNode, () => [["Id", int32_type], ["Kind", enum_type("Fable.Ripple.DebugNodeKind", int32_type, [["Source", 0], ["Computed", 1], ["Effect", 2]])], ["Label", string_type], ["IsNamed", bool_type], ["Binding", string_type], ["Target", obj_type], ["Value", string_type], ["Stale", bool_type], ["Sources", array_type(int32_type)], ["Observers", array_type(int32_type)], ["ScopeId", int32_type], ["Function", string_type], ["Site", string_type], ["Location", string_type], ["Runs", int32_type], ["Time", float64_type], ["CreatedIn", int32_type], ["LastUpdate", int32_type], ["Missed", int32_type]]);
}

/**
 * The parts of a node that are cheap to read, for lists and grouping.
 */
export class DebugBrief extends Record {
    constructor(Id, Kind, Label, IsNamed, Binding, Target, Tag, Function$, Site, Location) {
        super();
        this.Id = (Id | 0);
        this.Kind = Kind;
        this.Label = Label;
        this.IsNamed = IsNamed;
        this.Binding = Binding;
        this.Target = Target;
        this.Tag = Tag;
        this.Function = Function$;
        this.Site = Site;
        this.Location = Location;
    }
}

export function DebugBrief_$reflection() {
    return record_type("Fable.Ripple.DebugBrief", [], DebugBrief, () => [["Id", int32_type], ["Kind", enum_type("Fable.Ripple.DebugNodeKind", int32_type, [["Source", 0], ["Computed", 1], ["Effect", 2]])], ["Label", string_type], ["IsNamed", bool_type], ["Binding", string_type], ["Target", obj_type], ["Tag", string_type], ["Function", string_type], ["Site", string_type], ["Location", string_type]]);
}

/**
 * A scope: what one mount, list row or dynamic branch created.
 */
export class DebugScope extends Record {
    constructor(Id, Label, Detail, ParentId, Nodes, Children, Sources, OpenedBy, CreatedIn) {
        super();
        this.Id = (Id | 0);
        this.Label = Label;
        this.Detail = Detail;
        this.ParentId = (ParentId | 0);
        this.Nodes = Nodes;
        this.Children = Children;
        this.Sources = Sources;
        this.OpenedBy = (OpenedBy | 0);
        this.CreatedIn = (CreatedIn | 0);
    }
}

export function DebugScope_$reflection() {
    return record_type("Fable.Ripple.DebugScope", [], DebugScope, () => [["Id", int32_type], ["Label", string_type], ["Detail", string_type], ["ParentId", int32_type], ["Nodes", array_type(int32_type)], ["Children", array_type(int32_type)], ["Sources", array_type(int32_type)], ["OpenedBy", int32_type], ["CreatedIn", int32_type]]);
}

export function Debug_inferName(_arg, _arg_1) {
}

const Debug_noop = {
    Dispose() {
    },
};

export function Debug_onUpdate(_arg) {
    return Debug_noop;
}

export function Debug_brief(_arg) {
    return undefined;
}

export function Debug_nodesAt(_arg) {
    return new Int32Array([]);
}

export function Debug_isMuted(_arg) {
    return false;
}

export function Debug_describeTarget(_arg) {
    return "";
}

export function Debug_valueText(_arg) {
    return "";
}

export function Debug_siteForNaming(_arg) {
    return ["", false];
}

export function Debug_openedBy(_arg) {
    return -1;
}

export function Debug_missedWrites() {
    return 0;
}

export function Debug_whyIn(_arg, _arg_1) {
    return undefined;
}

export function Debug_flushesIn(_arg) {
    return 0;
}

export function Debug_trace(_arg) {
    return Debug_noop;
}

