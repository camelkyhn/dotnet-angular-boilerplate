import {AnnouncementSeverity, AnnouncementStatus} from "@shared/controller-proxies/controller-proxies";

export type AnnouncementColor = "primary" | "success" | "warning" | "danger" | "secondary" | "info";

interface IAnnouncementStyle {
	textKey: string;
	color: AnnouncementColor;
	iconClassName: string;
}

const SeverityStyles: Record<AnnouncementSeverity, IAnnouncementStyle> = {
	[AnnouncementSeverity.Info]: {textKey: "AnnouncementSeverityInfo", color: "primary", iconClassName: "ti-speakerphone"},
	[AnnouncementSeverity.Success]: {textKey: "AnnouncementSeveritySuccess", color: "success", iconClassName: "ti-circle-check"},
	[AnnouncementSeverity.Warning]: {textKey: "AnnouncementSeverityWarning", color: "warning", iconClassName: "ti-alert-triangle"},
	[AnnouncementSeverity.Danger]: {textKey: "AnnouncementSeverityDanger", color: "danger", iconClassName: "ti-alert-octagon"}
};

const StatusStyles: Record<AnnouncementStatus, IAnnouncementStyle> = {
	[AnnouncementStatus.Draft]: {textKey: "AnnouncementStatusDraft", color: "secondary", iconClassName: "ti-pencil"},
	[AnnouncementStatus.Scheduled]: {textKey: "AnnouncementStatusScheduled", color: "info", iconClassName: "ti-clock"},
	[AnnouncementStatus.Sending]: {textKey: "AnnouncementStatusSending", color: "warning", iconClassName: "ti-send"},
	[AnnouncementStatus.Sent]: {textKey: "AnnouncementStatusSent", color: "success", iconClassName: "ti-circle-check"}
};

export function getSeverityStyle(severity: AnnouncementSeverity): IAnnouncementStyle {
	return SeverityStyles[severity] ?? SeverityStyles[AnnouncementSeverity.Info];
}

export function getStatusStyle(status: AnnouncementStatus): IAnnouncementStyle {
	return StatusStyles[status] ?? StatusStyles[AnnouncementStatus.Draft];
}