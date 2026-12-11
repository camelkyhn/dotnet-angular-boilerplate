export function createToken(expiresInSeconds: number): string {
	const encode = (value: object) => Buffer.from(JSON.stringify(value)).toString("base64url");
	return `${encode({alg: "none", typ: "JWT"})}.${encode({exp: Math.floor(Date.now() / 1000) + expiresInSeconds})}.signature`;
}