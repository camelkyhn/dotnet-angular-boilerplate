// #if GEO
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, Injector, OnDestroy, OnInit, ViewChild} from "@angular/core";
// #else
import {ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, Injector, OnInit, ViewChild} from "@angular/core";
// #endif
import {NgForm} from "@angular/forms";
// #if GEO
import {Subject, Subscription, debounceTime, switchMap} from "rxjs";
// #endif
import {AppComponentBase} from "@shared/bases/app-component-base";
// #if GEO
import {
	AccountControllerProxy,
	CityControllerProxy,
	CountryControllerProxy,
	CreateOrUpdateAddressDto,
	ProfileDto,
	StateControllerProxy,
	UpdateProfileDto
} from "@shared/controller-proxies/controller-proxies";
// #else
import {AccountControllerProxy, ProfileDto, UpdateProfileDto} from "@shared/controller-proxies/controller-proxies";
// #endif
// #if GEO
import {ISelectItem} from "@shared/models/ui/SelectModels";
// #endif
import {CurrentProfileService} from "@shared/services/current-profile.service";
import {getFileRecordUrl} from "@shared/helpers/FileRecordHelper";
import {ImageCropComponent} from "@app/home/profile/components/image-crop/image-crop.component";

@Component({
	templateUrl: "./profile.component.html",
	styleUrl: "./profile.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
// #if GEO
export class ProfileComponent extends AppComponentBase implements OnInit, OnDestroy {
// #else
export class ProfileComponent extends AppComponentBase implements OnInit {
// #endif

	static readonly AcceptedImageTypes: string[] = ["image/jpeg", "image/png", "image/webp"];
	static readonly MaximumImageLength: number = 5 * 1024 * 1024;
	// #if GEO
	private static readonly CityPageSize = 50;
	private static readonly CitySearchDelayMs = 300;
	private static readonly SortByName = "Name asc";
	// #endif

	@ViewChild("imageInput") private _imageInput: ElementRef<HTMLInputElement>;

	readonly acceptedImageTypes: string = ProfileComponent.AcceptedImageTypes.join(",");

	profile: ProfileDto;
	firstName: string = "";
	lastName: string = "";
	// #if GEO
	countryId: number | undefined;
	stateId: number | undefined;
	cityId: number | undefined;
	firstLine: string = "";
	secondLine: string = "";
	postalCode: string = "";

	// #endif
	// #if GEO
	countryItems: ISelectItem<number>[] = [];
	stateItems: ISelectItem<number>[] = [];
	cityItems: ISelectItem<number>[] = [];
	// #endif
	isLoading: boolean = true;
	isSaving: boolean = false;
	isImageBusy: boolean = false;
	// #if GEO
	isStateListLoading: boolean = false;
	isCityListLoading: boolean = false;
	// #endif

	// #if GEO
	private readonly _citySearch = new Subject<string>();
	private _citySearchSubscription: Subscription;
	private _selectedCityItem: ISelectItem<number> | undefined;
	// #endif

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		// #if GEO
		private readonly _countryController: CountryControllerProxy,
		private readonly _stateController: StateControllerProxy,
		private readonly _cityController: CityControllerProxy,
		// #endif
		private readonly _currentProfileService: CurrentProfileService
	) {
		super(injector);
	}

	get imageUrl(): string | undefined {
		return getFileRecordUrl(this.profile?.imageFileRecordId);
	}

	get fullName(): string {
		return `${this.firstName ?? ""} ${this.lastName ?? ""}`.trim();
	}

	// #if GEO
	get hasStates(): boolean {
		return this.stateItems.length > 0;
	}

	get isAddressFilled(): boolean {
		return !this.OH.isNil(this.countryId) || !this.OH.isNil(this.cityId) || [this.firstLine, this.secondLine, this.postalCode].some(x => !this.SH.isNilOrEmpty(x?.trim()));
	}

	get isStateDisabled(): boolean {
		return this.OH.isNil(this.countryId) || !this.hasStates || this.isSaving;
	}

	get isCityDisabled(): boolean {
		return this.OH.isNil(this.countryId) || (this.hasStates && this.OH.isNil(this.stateId)) || this.isStateListLoading || this.isSaving;
	}

	get statePlaceholder(): string {
		return this.OH.isNil(this.countryId) ? this.l("SelectCountryFirst") : this.l("SelectPlaceholder");
	}

	get cityPlaceholder(): string {
		if (this.OH.isNil(this.countryId)) {
			return this.l("SelectCountryFirst");
		}

		return this.hasStates && this.OH.isNil(this.stateId) ? this.l("SelectStateFirst") : this.l("SelectPlaceholder");
	}

	// #endif
	// #if GEO
	ngOnInit(): void {
		this._citySearchSubscription = this._citySearch.pipe(
			debounceTime(ProfileComponent.CitySearchDelayMs),
			switchMap(text => {
				this.isCityListLoading = true;
				this._cdr.markForCheck();
				return this._cityController.getList({text: this.SH.isNilOrEmpty(text) ? undefined : text, countryId: this.countryId, stateId: this.stateId, pageSize: ProfileComponent.CityPageSize, pageNumber: 1, sortBy: ProfileComponent.SortByName});
			})
		).subscribe({
			next: result => {
				this.isCityListLoading = false;
				let items = result.items.map(x => ({value: x.city.id, label: x.city.name}));
				this.cityItems = this.withSelectedCity(items);
				this._cdr.markForCheck();
			},
			error: () => {
				this.isCityListLoading = false;
				this._cdr.markForCheck();
			}
		});
		this.loadCountries();
		this.loadProfile();
	}
	// #else
	ngOnInit(): void {
		this.loadProfile();
	}
	// #endif

	// #if GEO
	ngOnDestroy(): void {
		this._citySearchSubscription?.unsubscribe();
	}

	onCountryChange(): void {
		this.stateId = undefined;
		this.clearCity();
		this.loadStates();
	}

	onStateChange(): void {
		this.clearCity();
	}

	onCityChange(): void {
		this._selectedCityItem = this.cityItems.find(x => x.value === this.cityId);
	}

	onCitySearch(text: string): void {
		this._citySearch.next(text);
	}

	clearAddress(form: NgForm): void {
		this.countryId = undefined;
		this.stateId = undefined;
		this.stateItems = [];
		this.clearCity();
		this.firstLine = "";
		this.secondLine = "";
		this.postalCode = "";
		form.form.markAsDirty();
	}

	// #endif
	save(form: NgForm): void {
		// #if GEO
		let dto = new UpdateProfileDto({
			firstName: this.firstName,
			lastName: this.lastName,
			address: this.isAddressFilled
				? new CreateOrUpdateAddressDto({
					id: this.profile?.address?.address?.id,
					firstLine: this.firstLine,
					secondLine: this.SH.isNilOrEmpty(this.secondLine?.trim()) ? undefined : this.secondLine,
					postalCode: this.SH.isNilOrEmpty(this.postalCode?.trim()) ? undefined : this.postalCode,
					cityId: this.cityId
				})
				: undefined
		});
		// #else
		let dto = new UpdateProfileDto();
		dto.firstName = this.firstName;
		dto.lastName = this.lastName;
		// #endif
		this.setSaving(true);
		this._accountController.updateProfile(dto).subscribe({
			next: result => {
				this.setSaving(false);
				this.uiToastService.success(this.l("ProfileSaved"));
				this.applyProfile(result);
				form.form.markAsPristine();
			},
			error: error => {
				this.setSaving(false);
				this.handleErrorResponse(error, form);
			}
		});
	}

	chooseImage(): void {
		this._imageInput.nativeElement.click();
	}

	onImageSelected(event: Event): void {
		let input = event.target as HTMLInputElement;
		let file = input.files?.[0];
		input.value = "";
		if (this.OH.isNil(file)) {
			return;
		}

		if (!ProfileComponent.AcceptedImageTypes.includes(file.type)) {
			this.uiToastService.error(this.l("InvalidImage"));
			return;
		}

		if (file.size > ProfileComponent.MaximumImageLength) {
			this.uiToastService.error(this.l("ImageTooLarge"));
			return;
		}

		this.uiModalService.show<ProfileDto>({
			title: this.l("CropImage"),
			component: ImageCropComponent,
			componentInputs: {file: file},
			isConfirmButtonVisible: false,
			isDismissedOnBackdropClick: false
		}).then(result => {
			if (result.isConfirmed && !this.OH.isNil(result.value)) {
				this.applyImage(result.value);
			}
		});
	}

	async removeImage(): Promise<void> {
		const isConfirmed = await this.uiModalService.confirm(this.l("RemoveImageQuestion"), this.l("AreYouSure"));
		if (!isConfirmed) {
			return;
		}

		this.isImageBusy = true;
		this._cdr.markForCheck();
		this._accountController.deleteUserImage().subscribe({
			next: result => {
				this.isImageBusy = false;
				this.uiToastService.success(this.l("ImageRemoved"));
				this.applyImage(result);
				this._cdr.markForCheck();
			},
			error: error => {
				this.isImageBusy = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	private loadProfile(): void {
		this._accountController.getProfile().subscribe({
			next: result => {
				this.isLoading = false;
				this.applyProfile(result);

				this._cdr.markForCheck();
			},
			error: error => {
				this.isLoading = false;
				this.handleErrorResponse(error);
				this._cdr.markForCheck();
			}
		});
	}

	// #if GEO
	private loadCountries(): void {
		this._countryController.getList({pageNumber: 1, isAllData: true, sortBy: ProfileComponent.SortByName}).subscribe({
			next: result => {
				this.countryItems = result.items.map(x => ({value: x.country.id, label: x.country.name, description: x.country.code}));
				this._cdr.markForCheck();
			}
		});
	}

	private loadStates(): void {
		this.stateItems = [];
		if (this.OH.isNil(this.countryId)) {
			return;
		}

		let countryId = this.countryId;
		this.isStateListLoading = true;
		this._stateController.getList({countryId: countryId, pageNumber: 1, isAllData: true, sortBy: ProfileComponent.SortByName}).subscribe({
			next: result => {
				if (countryId !== this.countryId) {
					return;
				}

				this.isStateListLoading = false;
				this.stateItems = result.items.map(x => ({value: x.state.id, label: x.state.name}));
				this._cdr.markForCheck();
			},
			error: () => {
				this.isStateListLoading = false;
				this._cdr.markForCheck();
			}
		});
	}

	private clearCity(): void {
		this.cityId = undefined;
		this._selectedCityItem = undefined;
		this.cityItems = [];
	}

	private withSelectedCity(items: ISelectItem<number>[]): ISelectItem<number>[] {
		if (this.OH.isNil(this._selectedCityItem) || items.some(x => x.value === this._selectedCityItem.value)) {
			return items;
		}

		return [this._selectedCityItem, ...items];
	}

	// #endif
	private applyProfile(profile: ProfileDto): void {
		this.profile = profile;
		this.firstName = profile.firstName;
		this.lastName = profile.lastName;
		// #if GEO
		let view = profile.address;
		let address = view?.address;
		let isCountryChanged = view?.countryId !== this.countryId;
		this.countryId = view?.countryId;
		this.stateId = view?.stateId ?? undefined;
		this.cityId = address?.cityId;
		this._selectedCityItem = this.OH.isNil(address) ? undefined : {value: address.cityId, label: view.cityName};
		this.cityItems = this.withSelectedCity([]);
		this.firstLine = address?.firstLine ?? "";
		this.secondLine = address?.secondLine ?? "";
		this.postalCode = address?.postalCode ?? "";
		if (isCountryChanged || this.OH.isNil(this.countryId)) {
			this.loadStates();
		}

		// #endif
		this._currentProfileService.set(profile);
		this._cdr.markForCheck();
	}

	private applyImage(profile: ProfileDto): void {
		this.profile = new ProfileDto({...this.profile, imageFileRecordId: profile.imageFileRecordId});
		this._currentProfileService.set(this.profile);
		this._cdr.markForCheck();
	}

	private setSaving(isSaving: boolean): void {
		this.isSaving = isSaving;
		this._cdr.markForCheck();
	}
}