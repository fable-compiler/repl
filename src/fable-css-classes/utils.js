const fsharpKeywords = new Set([
    "abstract", "and", "as", "assert", "base", "begin", "class", "default", "delegate", "do", "done",
    "downcast", "downto", "elif", "else", "end", "exception", "extern", "false", "finally", "fixed",
    "for", "fun", "function", "global", "if", "in", "inherit", "inline", "interface", "internal",
    "lazy", "let", "match", "member", "module", "mutable", "namespace", "new", "not", "null", "of",
    "open", "or", "override", "private", "public", "rec", "return", "select", "static", "struct",
    "then", "to", "true", "try", "type", "upcast", "use", "val", "void", "when", "while", "with",
    "yield", "const"
]);

const identifierRegex = /^[A-Za-z_][A-Za-z0-9_]*$/;

export const isCssModule = (fileName) => /\.module\.css$/.test(fileName);

const toCamelCase = (str) => str.replace(/[-_]+(\w)/g, (_, char) => char.toUpperCase());

export const sanitizeName = (str, transformToCamelCase) => {
    const name = transformToCamelCase ? toCamelCase(str) : str;

    if (identifierRegex.test(name) && !fsharpKeywords.has(name)) {
        return name;
    }

    return "``" + name + "``";
};

export const escapeStringLiteral = (str) => str.replace(/\\/g, "\\\\").replace(/"/g, "\\\"");
