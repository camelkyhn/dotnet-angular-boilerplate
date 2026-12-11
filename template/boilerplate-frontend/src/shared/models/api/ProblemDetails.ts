export interface ProblemDetails {
	type?: string;
	title?: string;
	status?: number;
	detail?: string;
	code?: string;
	traceId?: string;
	errors?: {[key: string]: string[]};
	exceptionType?: string;
	exceptionMessage?: string;
}