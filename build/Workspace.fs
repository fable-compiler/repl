module Build.Workspace

open EasyBuild.FileSystemProvider

[<Literal>]
let root = __SOURCE_DIRECTORY__ + "/../"

type Workspace = AbsoluteFileSystem<root>

/// Paths that may not exist yet when the build project is compiled.
type VirtualWorkspace =
    VirtualFileSystem<
        root,
        """
node_modules/
    @fable-org/
        fable-metadata/
            package.json
            lib/
        fable-standalone/
            package.json
            dist/
            src/
src/
    Standalone/
    App/
        fableBuild/
        public/
            metadata/
            presets/
            js/
                repl/
                precompiled/
                npm/
"""
     >
