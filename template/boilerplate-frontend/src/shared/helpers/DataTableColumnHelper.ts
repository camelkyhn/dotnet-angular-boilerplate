import {DataTableRowColumnType, IDataTableRowColumn} from "@shared/models/ui/DataTableModels";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import * as sh from "@shared/helpers/StringHelper";

export function createUserColumn(fullName: string | null | undefined, imageFileRecordId: string | null | undefined): IDataTableRowColumn {
	if (sh.isNilOrEmpty(fullName?.trim())) {
		return {value: "-", type: DataTableRowColumnType.Text, class: "text-start"};
	}

	return {value: fullName, type: DataTableRowColumnType.AvatarAndName, class: "text-start", imageUrl: getFileRecordUrl(imageFileRecordId), avatarName: fullName};
}