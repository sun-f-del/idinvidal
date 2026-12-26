/** 後端上傳時產生的小圖寬度，需與 Files/ImageProcessor.cs 相同。 */
const WIDTHS = [800, 1280];

/** 讓瀏覽器依顯示寬度選擇較小的圖片。用於寬度由版面決定的圖片。 */
export function srcsetOf(url: string): string {
  return WIDTHS.map((width) => `${url}?width=${width} ${width}w`).join(', ');
}
