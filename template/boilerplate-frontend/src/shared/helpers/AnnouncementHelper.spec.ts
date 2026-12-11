import {describe, expect, it} from "vitest";
import {AnnouncementSeverity, AnnouncementStatus} from "@shared/controller-proxies/controller-proxies";
import {getSeverityStyle, getStatusStyle} from "@shared/helpers/AnnouncementHelper";

describe("AnnouncementHelper", () => {
	it("gives every severity and status its own style", () => {
		expect(getSeverityStyle(AnnouncementSeverity.Danger)).toEqual({textKey: "AnnouncementSeverityDanger", color: "danger", iconClassName: "ti-alert-octagon"});
		expect(getStatusStyle(AnnouncementStatus.Scheduled)).toEqual({textKey: "AnnouncementStatusScheduled", color: "info", iconClassName: "ti-clock"});
	});

	it("falls back to the info severity and the draft status for unknown values", () => {
		expect(getSeverityStyle(<AnnouncementSeverity>99).textKey).toBe("AnnouncementSeverityInfo");
		expect(getStatusStyle(<AnnouncementStatus>99).textKey).toBe("AnnouncementStatusDraft");
	});
});