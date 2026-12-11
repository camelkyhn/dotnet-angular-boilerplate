export function downloadFile(content: Blob, fileName: string): void {
	const url = URL.createObjectURL(content);
	const link = document.createElement("a");
	link.href = url;
	link.download = fileName;
	link.click();
	URL.revokeObjectURL(url);
}

export function formatFileSize(length: number, culture: string): string {
	const units = ["B", "KB", "MB", "GB"];
	let size = length;
	let unitIndex = 0;
	while (size >= 1024 && unitIndex < units.length - 1) {
		size /= 1024;
		unitIndex++;
	}

	return `${size.toLocaleString(culture, {maximumFractionDigits: unitIndex === 0 ? 0 : 1})} ${units[unitIndex]}`;
}