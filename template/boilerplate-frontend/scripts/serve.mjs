import {execFileSync, spawn} from "node:child_process";
import {X509Certificate} from "node:crypto";
import {existsSync, mkdirSync, readFileSync} from "node:fs";
import {homedir} from "node:os";
import {join} from "node:path";

const certificateFolder = process.env.APPDATA ? join(process.env.APPDATA, "ASP.NET", "https") : join(homedir(), ".aspnet", "https");
const certificateFile = join(certificateFolder, "boilerplate.web.client.pem");
const keyFile = join(certificateFolder, "boilerplate.web.client.key");

function isCertificateUsable() {
	if (!existsSync(certificateFile) || !existsSync(keyFile)) {
		return false;
	}

	return new Date(new X509Certificate(readFileSync(certificateFile)).validTo) > new Date();
}

if (!isCertificateUsable()) {
	mkdirSync(certificateFolder, {recursive: true});
	execFileSync("dotnet", ["dev-certs", "https", "--export-path", certificateFile, "--format", "Pem", "--no-password"], {stdio: "inherit"});
}

execFileSync(process.execPath, [join("scripts", "tabler-icons.mjs")], {stdio: "inherit"});

const angularCli = join("node_modules", "@angular", "cli", "bin", "ng.js");
const server = spawn(process.execPath, [angularCli, "serve", "--ssl", "--ssl-cert", certificateFile, "--ssl-key", keyFile, ...process.argv.slice(2)], {stdio: "inherit"});
server.on("exit", code => process.exit(code ?? 0));
for (const signal of ["SIGINT", "SIGTERM"]) {
	process.on(signal, () => server.kill(signal));
}