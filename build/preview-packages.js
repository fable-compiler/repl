import { createRequire } from "node:module";
import { mkdirSync, rmSync, writeFileSync } from "node:fs";
import { resolve } from "node:path";
import { build } from "vite";

const root = resolve(import.meta.dirname, "..");
const require = createRequire(resolve(root, "package.json"));

const entryDir = resolve(root, ".preview-packages");
const outDir = process.argv[2];

if (!outDir) {
    throw new Error("Pass the output directory as the first argument.");
}

const packages = [
    ["react", "react"],
    ["react-dom", "react-dom"],
    ["react-dom/client", "react-dom-client"],
];

const identifier = /^[A-Za-z_$][\w$]*$/;

const reserved = new Set([
    "await",
    "break",
    "case",
    "catch",
    "class",
    "const",
    "continue",
    "debugger",
    "default",
    "delete",
    "do",
    "else",
    "enum",
    "export",
    "extends",
    "false",
    "finally",
    "for",
    "function",
    "if",
    "import",
    "in",
    "instanceof",
    "new",
    "null",
    "return",
    "super",
    "switch",
    "this",
    "throw",
    "true",
    "try",
    "typeof",
    "var",
    "void",
    "while",
    "with",
    "yield",
]);

rmSync(entryDir, { recursive: true, force: true });
mkdirSync(entryDir, { recursive: true });

const input = {};

for (const [specifier, name] of packages) {
    // `export *` from a CommonJS module exports nothing, so the names are read off the loaded
    // module and re-exported one by one.
    const names = Object.keys(require(specifier)).filter(
        (key) =>
            key !== "default" && identifier.test(key) && !reserved.has(key),
    );

    const file = resolve(entryDir, `${name}.js`);

    writeFileSync(
        file,
        [
            `import cjs from "${specifier}";`,
            "export default cjs;",
            `export const { ${names.join(", ")} } = cjs;`,
            "",
        ].join("\n"),
    );

    input[name] = file;
}

try {
    await build({
        configFile: false,
        root,
        logLevel: "warn",
        build: {
            outDir,
            emptyOutDir: true,
            target: "esnext",
            rollupOptions: {
                input,
                // One shared chunk holds react, so every entry sees the same copy and hooks work.
                preserveEntrySignatures: "allow-extension",
                output: {
                    format: "es",
                    entryFileNames: "[name].js",
                    chunkFileNames: "[name]-[hash].js",
                },
            },
        },
    });
} finally {
    rmSync(entryDir, { recursive: true, force: true });
}
