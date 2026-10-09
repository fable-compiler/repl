module Build.Pipeline

open EasyBuild.Tools.Npm
open Build.Workspace
open Build.FableCssClasses

/// What `build` and `watch` both need in place before Fable runs: the browser compiler, the
/// preview's npm bundles, one precompiled assembly per library set, and the generated class
/// names. The examples are checked first because they are the cheapest thing to get wrong.
let prepare () =
    Npm.install ()

    Build.CompilerAssets.run ()

    Build.PreviewPackages.run ()

    Build.Precompile.runIfNeeded ()

    Build.Examples.check ()

    FableCssClasses.run (workingDirectory = Workspace.src.App.``.``)
