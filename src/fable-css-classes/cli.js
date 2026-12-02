#!/usr/bin/env node
import path from "path";
import postcss from "postcss";
import fs from "fs/promises";
import { parseArgs } from "util";
import { ClassCollector } from "./classCollector.js";
import { PostcssCollectorPlugin } from "./postcssCollectorPlugin.js";
import { findCssFiles } from "./cssFiles.js";
import { isCssModule } from "./utils.js";

const helpText = `fable-css-classes

Generate F# literals for all the CSS classes found in <source> folder

Usage: fable-css-classes [source] [options]

Positionals:
  source  Folder where the CSS files are located                    [default: "."]

Options:
      --outFile    Output file where the literals will be written
                                                        [default: "CssClasses.fs"]
      --internal   Mark the generated module as internal            [default: true]
                   (use --no-internal to generate a public module)
      --camelCase  Transform the class names to camelCase          [default: false]
  -h, --help       Show help
`;

const { values, positionals } = parseArgs({
    allowPositionals: true,
    allowNegative: true,
    options: {
        outFile: { type: "string", default: "CssClasses.fs" },
        internal: { type: "boolean", default: true },
        camelCase: { type: "boolean", default: false },
        help: { type: "boolean", short: "h", default: false }
    }
});

if (values.help) {
    console.log(helpText);
    process.exit(0);
}

const sourceFolder = path.normalize(positionals[0] ?? ".");
const destinationFile = path.normalize(values.outFile);

const stats = await fs.stat(sourceFolder).catch(() => undefined);

if (!stats?.isDirectory()) {
    console.error(`Source folder not found: ${sourceFolder}`);
    process.exit(1);
}

const entries = await findCssFiles(sourceFolder);
const classCollector = new ClassCollector(sourceFolder, destinationFile, values.internal, values.camelCase);

for (const entry of entries) {
    if (isCssModule(entry)) {
        console.warn(`Warning: ${entry} is a CSS module, the bundler rewrites its class names`);
    }

    const cssContent = await fs.readFile(entry, "utf8");
    const plugins = [PostcssCollectorPlugin({ collector: classCollector })];

    await postcss(plugins).process(cssContent, { from: entry });
}

await classCollector.writeToFile();

console.log("Generation completed");
