import {ChangeDetectionStrategy, ChangeDetectorRef, Component, Injector, Input, OnInit} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {GetCountryForViewDto, CountryControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";

@Component({
	selector: "app-country-info",
	templateUrl: "./country-info.component.html",
	styles: [".geo-info-loading { height: 10rem; }"],
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class CountryInfoComponent extends AppComponentBase implements OnInit {

	@Input() countryId: number;

	view: GetCountryForViewDto;
	isLoading: boolean = true;

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _countryController: CountryControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	ngOnInit(): void {
		this._countryController.get(this.countryId).subscribe({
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