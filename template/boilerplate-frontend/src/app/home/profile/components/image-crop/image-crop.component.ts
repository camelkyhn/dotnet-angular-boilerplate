import {AfterViewInit, ChangeDetectionStrategy, ChangeDetectorRef, Component, ElementRef, HostListener, Injector, Input, OnDestroy, OnInit, ViewChild} from "@angular/core";
import {AppComponentBase} from "@shared/bases/app-component-base";
import {AccountControllerProxy} from "@shared/controller-proxies/controller-proxies";
import {ModalRef} from "@shared/models/ui/ModalModels";

@Component({
	selector: "app-image-crop",
	templateUrl: "./image-crop.component.html",
	styleUrl: "./image-crop.component.scss",
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class ImageCropComponent extends AppComponentBase implements OnInit, AfterViewInit, OnDestroy {

	private static readonly MaximumZoom = 4;
	private static readonly KeyboardMoveStepPx = 10;
	private static readonly KeyboardZoomStep = 0.1;
	private static readonly WheelZoomFactor = 0.0015;

	@Input() file: File;

	@ViewChild("viewport") private _viewport: ElementRef<HTMLElement>;

	imageUrl: string;
	zoom: number = 1;
	offsetX: number = 0;
	offsetY: number = 0;
	isImageLoaded: boolean = false;
	isSaving: boolean = false;

	private _naturalWidth: number = 0;
	private _naturalHeight: number = 0;
	private _viewportSize: number = 0;
	private _dragStart: {pointerId: number, x: number, y: number, offsetX: number, offsetY: number};

	constructor(injector: Injector,
		private readonly _cdr: ChangeDetectorRef,
		private readonly _accountController: AccountControllerProxy,
		private readonly _modalRef: ModalRef
	) {
		super(injector);
	}

	get minimumZoom(): number {
		return 1;
	}

	get maximumZoom(): number {
		return ImageCropComponent.MaximumZoom;
	}

	get scale(): number {
		return this.baseScale * this.zoom;
	}

	get imageTransform(): string {
		return `translate(${this.offsetX}px, ${this.offsetY}px) scale(${this.scale})`;
	}

	private get baseScale(): number {
		let shortSide = Math.min(this._naturalWidth, this._naturalHeight);
		return shortSide > 0 ? this._viewportSize / shortSide : 1;
	}

	ngOnInit(): void {
		this.imageUrl = URL.createObjectURL(this.file);
	}

	ngAfterViewInit(): void {
		this.measureViewport();
	}

	ngOnDestroy(): void {
		URL.revokeObjectURL(this.imageUrl);
	}

	@HostListener("window:resize")
	onWindowResize(): void {
		let center = this.getCenterInImage();
		this.measureViewport();
		this.centerOn(center);
	}

	onImageLoad(event: Event): void {
		let image = event.target as HTMLImageElement;
		this._naturalWidth = image.naturalWidth;
		this._naturalHeight = image.naturalHeight;
		this.measureViewport();
		this.zoom = 1;
		this.centerOn({x: this._naturalWidth / 2, y: this._naturalHeight / 2});
		this.isImageLoaded = true;
		this._cdr.markForCheck();
	}

	onPointerDown(event: PointerEvent): void {
		if (!this.isImageLoaded || this.isSaving) {
			return;
		}

		this._viewport.nativeElement.setPointerCapture(event.pointerId);
		this._dragStart = {pointerId: event.pointerId, x: event.clientX, y: event.clientY, offsetX: this.offsetX, offsetY: this.offsetY};
		event.preventDefault();
	}

	onPointerMove(event: PointerEvent): void {
		if (this._dragStart?.pointerId !== event.pointerId) {
			return;
		}

		this.offsetX = this._dragStart.offsetX + event.clientX - this._dragStart.x;
		this.offsetY = this._dragStart.offsetY + event.clientY - this._dragStart.y;
		this.clampOffsets();
		this._cdr.markForCheck();
	}

	onPointerUp(event: PointerEvent): void {
		if (this._dragStart?.pointerId === event.pointerId) {
			this._dragStart = undefined;
		}
	}

	onWheel(event: WheelEvent): void {
		if (!this.isImageLoaded || this.isSaving) {
			return;
		}

		event.preventDefault();
		this.setZoom(this.zoom * (1 - event.deltaY * ImageCropComponent.WheelZoomFactor));
	}

	onKeydown(event: KeyboardEvent): void {
		if (!this.isImageLoaded || this.isSaving) {
			return;
		}

		let step = ImageCropComponent.KeyboardMoveStepPx;
		switch (event.key) {
			case "ArrowLeft":
				this.moveBy(step, 0);
				break;
			case "ArrowRight":
				this.moveBy(-step, 0);
				break;
			case "ArrowUp":
				this.moveBy(0, step);
				break;
			case "ArrowDown":
				this.moveBy(0, -step);
				break;
			case "+":
			case "=":
				this.setZoom(this.zoom + ImageCropComponent.KeyboardZoomStep);
				break;
			case "-":
				this.setZoom(this.zoom - ImageCropComponent.KeyboardZoomStep);
				break;
			default:
				return;
		}

		event.preventDefault();
	}

	onZoomInput(value: number | string): void {
		this.setZoom(Number(value));
	}

	save(): void {
		if (!this.isImageLoaded || this.isSaving) {
			return;
		}

		let area = this.getCropArea();
		this.setSaving(true);
		this._accountController.updateUserImage({data: this.file, fileName: this.file.name}, area.x, area.y, area.size).subscribe({
			next: result => {
				this.setSaving(false);
				this.uiToastService.success(this.l("ImageSaved"));
				this._modalRef.confirm(result);
			},
			error: error => {
				this.setSaving(false);
				this.handleErrorResponse(error);
			}
		});
	}

	close(): void {
		this._modalRef.dismiss();
	}

	getCropArea(): {x: number, y: number, size: number} {
		let size = Math.min(Math.round(this._viewportSize / this.scale), this._naturalWidth, this._naturalHeight);
		let x = Math.min(Math.max(Math.round(-this.offsetX / this.scale), 0), this._naturalWidth - size);
		let y = Math.min(Math.max(Math.round(-this.offsetY / this.scale), 0), this._naturalHeight - size);
		return {x, y, size};
	}

	private setZoom(zoom: number): void {
		let center = this.getCenterInImage();
		this.zoom = Math.min(Math.max(zoom, this.minimumZoom), this.maximumZoom);
		this.centerOn(center);
		this._cdr.markForCheck();
	}

	private moveBy(x: number, y: number): void {
		this.offsetX += x;
		this.offsetY += y;
		this.clampOffsets();
		this._cdr.markForCheck();
	}

	private measureViewport(): void {
		this._viewportSize = this._viewport?.nativeElement.clientWidth ?? 0;
	}

	private getCenterInImage(): {x: number, y: number} {
		return {x: (this._viewportSize / 2 - this.offsetX) / this.scale, y: (this._viewportSize / 2 - this.offsetY) / this.scale};
	}

	private centerOn(point: {x: number, y: number}): void {
		this.offsetX = this._viewportSize / 2 - point.x * this.scale;
		this.offsetY = this._viewportSize / 2 - point.y * this.scale;
		this.clampOffsets();
	}

	private clampOffsets(): void {
		let width = this._naturalWidth * this.scale;
		let height = this._naturalHeight * this.scale;
		this.offsetX = Math.min(Math.max(this.offsetX, this._viewportSize - width), 0);
		this.offsetY = Math.min(Math.max(this.offsetY, this._viewportSize - height), 0);
	}

	private setSaving(isSaving: boolean): void {
		this.isSaving = isSaving;
		if (isSaving) {
			this._modalRef.showLoading();
		} else {
			this._modalRef.hideLoading();
		}

		this._cdr.markForCheck();
	}
}