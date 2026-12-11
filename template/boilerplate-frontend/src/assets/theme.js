(function () {
	var theme = null;
	try {
		theme = JSON.parse(localStorage.getItem("theme"));
	} catch (error) {
	}

	if (theme !== "light" && theme !== "dark") {
		theme = window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
	}

	document.documentElement.setAttribute("data-bs-theme", theme);
})();