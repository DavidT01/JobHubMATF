import { Observable } from 'rxjs';

/**
 * Opens a file fetched with an authenticated request (for example a CV) in a new tab.
 * Call it directly from a click handler: the tab is opened before the download starts,
 * otherwise the browser blocks it as a popup. If the tab is blocked anyway, the file is downloaded.
 */
export function openFileInNewTab(file$: Observable<Blob>, fileName: string, onError: (error: unknown) => void): void {
  const tab = window.open('', '_blank');
  file$.subscribe({
    next: file => {
      const url = URL.createObjectURL(file);
      if (tab) {
        tab.location.href = url;
      } else {
        const link = document.createElement('a');
        link.href = url;
        link.download = fileName;
        link.click();
      }
      setTimeout(() => URL.revokeObjectURL(url), 60_000);
    },
    error: error => {
      tab?.close();
      onError(error);
    },
  });
}
