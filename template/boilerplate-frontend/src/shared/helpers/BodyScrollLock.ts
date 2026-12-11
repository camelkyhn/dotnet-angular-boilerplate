import * as oh from "@shared/helpers/ObjectHelper";

export class BodyScrollLock {

	private bodyStyle: {overflow: string, paddingRight: string} = null;

	lock(): void {
		if (!oh.isNil(this.bodyStyle)) {
			return;
		}

		let scrollbarWidth = BodyScrollLock.getScrollbarWidth();
		this.bodyStyle = {overflow: document.body.style.overflow, paddingRight: document.body.style.paddingRight};
		document.body.style.overflow = "hidden";
		if (scrollbarWidth > 0) {
			document.body.style.paddingRight = `${scrollbarWidth}px`;
		}
		document.body.classList.add("modal-open");
	}

	unlock(): void {
		if (oh.isNil(this.bodyStyle)) {
			return;
		}

		document.body.style.overflow = this.bodyStyle.overflow;
		document.body.style.paddingRight = this.bodyStyle.paddingRight;
		document.body.classList.remove("modal-open");
		this.bodyStyle = null;
	}

	private static getScrollbarWidth(): number {
		if (window.innerWidth <= document.documentElement.clientWidth) {
			return 0;
		}

		let probeElement = document.createElement("div");
		probeElement.style.cssText = "position: absolute; top: -9999px; width: 100px; height: 100px; overflow: scroll;";
		document.body.appendChild(probeElement);
		let scrollbarWidth = probeElement.offsetWidth - probeElement.clientWidth;
		probeElement.remove();
		return scrollbarWidth;
	}
}