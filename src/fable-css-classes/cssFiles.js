import fs from "fs/promises";
import path from "path";

const ignoredDirectories = new Set(["node_modules", "bin", "obj", "dist"]);

export const findCssFiles = async (folder) => {
    const entries = await fs.readdir(folder, { withFileTypes: true });
    const files = [];

    for (const entry of entries.sort((a, b) => a.name.localeCompare(b.name))) {
        const entryPath = path.join(folder, entry.name);

        if (entry.isDirectory()) {
            if (entry.name.startsWith(".") || ignoredDirectories.has(entry.name)) {
                continue;
            }

            files.push(...await findCssFiles(entryPath));
        } else if (entry.isFile() && entry.name.endsWith(".css")) {
            files.push(entryPath);
        }
    }

    return files;
};
