import {ChangeDetectionStrategy, Component, Injector} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {ApplicationVariableService} from "@shared/services/application-variable.service";
import {PermissionConsts} from "@shared/constants/PermissionConsts";

@Component({
	selector: "app-maintenance-banner",
	templateUrl: "./maintenance-banner.component.html",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class MaintenanceBannerComponent extends AppComponentBase {

	constructor(injector: Injector,
		readonly applicationVariableService: ApplicationVariableService
	) {
		super(injector);
	}

	get message(): string {
		return this.applicationVariableService.maintenanceMessage() || this.l("MaintenanceMode");
	}

	canMakeChanges(): boolean {
		return this.isGranted(PermissionConsts.SystemApplicationVariableCreateOrUpdate);
	}
}