import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetUserRoleForViewDto, UserRoleControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-user-role-info",
	templateUrl: "./user-role-info.component.html",
	styleUrls: ["./user-role-info.component.scss"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class UserRoleInfoComponent extends AppComponentBase implements OnInit {

	@Input() userRoleId: number;

	userRoleView: GetUserRoleForViewDto;
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _userRoleController: UserRoleControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._userRoleController.get(this.userRoleId).subscribe({
			next: result => {
				this.userRoleView = result;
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