/** 技能頁上各技能的錨點。id 不可包含空白。 */
export const skillAnchor = (name: string): string => name.trim().replace(/\s+/g, '-');
