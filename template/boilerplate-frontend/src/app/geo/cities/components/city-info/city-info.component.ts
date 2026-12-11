import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetCityForViewDto, CityControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

@Component({
	selector: "app-city-info",
	templateUrl: "./city-info.component.html",
	styles: [".geo-info-loading { height: 10rem; }"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CityInfoComponent extends AppComponentBase implements OnInit {

	@Input() cityId: number;

	view: GetCityForViewDto;
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _cityController: CityControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._cityController.get(this.cityId).subscribe({
			next: result => {
				this.view = result;
				this.isLoading = false;
				this._cdr.markForCheck();
			},
			error: error => {
				this.handleErrorResponse(error);
				this.close();
			}
		});
	}

	getImageUrl(imageFileRecordId: string | undefined): string | undefined {
		return getFileRecordUrl(imageFileRecordId);
	}

	close(): void {
		this._modalRef.dismiss();
	}
}