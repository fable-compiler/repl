export default class StringBuilder {
    constructor() {
        this._lines = [];
    }

    write(text = "") {
        this._lines.push(text);
    }

    writeLine(text = "") {
        this._lines.push(text);
        this._lines.push("\n");
    }

    indent(factor = 1) {
        this.write(" ".repeat(factor * 4));
    }

    toString() {
        return this._lines.join("");
    }
}
