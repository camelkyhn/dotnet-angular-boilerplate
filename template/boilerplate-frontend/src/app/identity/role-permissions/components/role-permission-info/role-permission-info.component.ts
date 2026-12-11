import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetRolePermissionForViewDto, RolePermissionControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-role-permission-info",
	templateUrl: "./role-permission-info.component.html",
	styleUrls: ["./role-permission-info.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RolePermissionInfoComponent extends AppComponentBase implements OnInit {

	@Input() rolePermissionId: number;

	rolePermissionView: GetRolePermissionForViewDto;
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _rolePermissionController: RolePermissionControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._rolePermissionController.get(this.rolePermissionId).subscribe({
			next: result => {
				this.rolePermissionView = result;
				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.handleErrorResponse(error);
				this.close();
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}
}