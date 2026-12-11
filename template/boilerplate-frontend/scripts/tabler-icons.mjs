import {readdirSync, readFileSync, writeFileSync, existsSync} from "node:fs";
import {join, relative} from "node:path";

const packageFolder = join("node_modules", "@tabler", "icons-webfont", "dist");
const sourceFolder = "src";
const outputFile = join(sourceFolder, "shared", "styles", "tabler-icons-subset.css");
const fontFolder = relative(join(sourceFolder, "shared", "styles"), join(packageFolder, "fonts")).replaceAll("\\", "/");
const sourceExtensions = [".html", ".ts", ".scss"];

function readSourceFiles(folder) {
	return readdirSync(folder, {withFileTypes: true}).flatMap(entry => {
		const path = join(folder, entry.name);
		if (entry.isDirectory()) {
			return readSourceFiles(path);
		}

		return sourceExtensions.some(extension => entry.name.endsWith(extension)) ? [readFileSync(path, "utf8")] : [];
	});
}

function coversAny(fontFace, codePoints) {
	const ranges = /unicode-range: ([^;]+);/.exec(fontFace)[1].split(",").map(range => range.trim().slice(2).split("-").map(value => parseInt(value, 16)));
	return codePoints.some(codePoint => ranges.some(([start, end = start]) => codePoint >= start && codePoint <= end));
}

const css = readFileSync(join(packageFolder, "tabler-icons.css"), "utf8").replaceAll("\r\n", "\n");
const firstIconRule = css.search(/^\.ti-[a-z0-9-]+:before \{/m);
const iconRules = new Map([...css.matchAll(/^\.ti-([a-z0-9-]+):before \{\n {2}content: "(\\[0-9a-f]+)";\n\}/gm)].map(match => [match[1], match[2]]));
const usedIcons = [...new Set(readSourceFiles(sourceFolder).flatMap(content => [...content.matchAll(/\bti-([a-z0-9-]+)/g)].map(match => match[1])).filter(name => iconRules.has(name)))].sort();
const codePoints = usedIcons.map(name => parseInt(iconRules.get(name).slice(1), 16));
const base = css.slice(0, firstIconRule).trim().replaceAll("url(\"./fonts/", `url("${fontFolder}/`).replace(/@font-face \{[^}]*\}\n*/g, fontFace => coversAny(fontFace, codePoints) ? fontFace : "");
const rules = usedIcons.map(name => `.ti-${name}:before {\n  content: "${iconRules.get(name)}";\n}`);
const subset = [base, ...rules].join("\n\n");

if (process.argv.includes("--check")) {
	if (!existsSync(outputFile) || readFileSync(outputFile, "utf8").replaceAll("\r\n", "\n") !== subset) {
		console.error(`${outputFile} does not match the icons used in ${sourceFolder}. Run "npm run icons" and commit the result.`);
		process.exit(1);
	}
} else {
	writeFileSync(outputFile, subset);
	console.log(`${outputFile} was written with ${usedIcons.length} icons.`);
}