import {appConfig} from "@shared/helpers/AppConfigHelper";
import * as sh from "@shared/helpers/StringHelper";

const FileRecordPath: string = "/System/FileRecord/Get/";

export function getFileRecordUrl(fileRecordId: string | null | undefined): string | undefined {
	return sh.isNilOrEmpty(fileRecordId) ? undefined : `${appConfig.backendApiUrl}${FileRecordPath}${encodeURIComponent(fileRecordId)}`;
}

export function toAbsoluteFileRecordUrls(html: string | null | undefined): string {
	return (html ?? "").replaceAll(`src="${FileRecordPath}`, `src="${appConfig.backendApiUrl}${FileRecordPath}`);
}