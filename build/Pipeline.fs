module Build.Pipeline

open EasyBuild.Tools.Npm
open Build.Workspace
open Build.FableCssClasses

let prepare () =
    Npm.install ()

    Build.CompilerAssets.run ()

    Build.PreviewPackages.run ()

    Build.Precompile.runIfNeeded ()

    Build.Examples.check ()

    FableCssClasses.run (workingDirectory = Workspace.src.App.``.``)
