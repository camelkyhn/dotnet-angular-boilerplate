import { Component, ChangeDetectionStrategy } from '@angular/core';
import {UiSpinnerService} from "@shared/services/ui-spinner.service";

@Component({
	selector: "app-root",
	template: `
		<div class="d-flex flex-column h-100 w-100" [inert]="uiSpinnerService.isVisible()">
			<app-navbar></app-navbar>
			<app-maintenance-banner></app-maintenance-banner>
			<!-- #if IMPERSONATION -->
			<app-impersonation-banner></app-impersonation-banner>
			<!-- #endif -->
			<app-sidebar></app-sidebar>
			<div class="app-content flex-1">
				<router-outlet></router-outlet>
			</div>
			<app-footer></app-footer>
		</div>
		<app-spinner-overlay [isVisible]="uiSpinnerService.isVisible()" [message]="uiSpinnerService.message()" [isFullScreen]="true"></app-spinner-overlay>
	`,
	changeDetection: ChangeDetectionStrategy.Eager,
	standalone: false
})
export class RootComponent {

	constructor(readonly uiSpinnerService: UiSpinnerService) {
	}
}
