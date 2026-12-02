import selectorParser from "postcss-selector-parser";

export const PostcssCollectorPlugin = (opts) => {
    return {
        postcssPlugin: "postcss-fable-css-classes",
        Root(root) {
            const file = root.source?.input.file;

            if (!file) {
                return;
            }

            const parser = selectorParser((selectors) => {
                selectors.walkClasses((node) => opts.collector.saveClass(file, node.value));
            });

            root.walkRules((rule) => parser.processSync(rule.selector));
        }
    };
};

PostcssCollectorPlugin.postcss = true;
