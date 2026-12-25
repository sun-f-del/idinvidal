"""移除字型中重複的部首與相容漢字對應，讓 PDF 抽取出的文字是標準漢字。

Noto Sans TC 的「小」(U+5C0F) 與部首「⼩」(U+2F29) 共用同一個字形。PDF 產生器由字形
反查字元時可能選到部首，使 ATS 或關鍵字搜尋失敗。字形本身不會改變。

用法：pip install fonttools
      python tools/fix-font-cmap.py <原始字型.otf> <輸出.otf>
"""
import sys
from collections import defaultdict

from fontTools.ttLib import TTFont

DUPLICATE_RANGES = (
    (0x2E80, 0x2FDF),    # CJK 部首補充、康熙部首
    (0xF900, 0xFAFF),    # CJK 相容漢字
    (0x2F800, 0x2FA1F),  # CJK 相容漢字補充
)


def is_duplicate_block(code: int) -> bool:
    return any(start <= code <= end for start, end in DUPLICATE_RANGES)


source, target = sys.argv[1:3]
font = TTFont(source)
codes_by_glyph = defaultdict(set)
for table in font["cmap"].tables:
    if table.isUnicode() and table.format != 14:
        for code, glyph in table.cmap.items():
            codes_by_glyph[glyph].add(code)

# 只移除另有標準字元可用的對應
removable = {
    code
    for codes in codes_by_glyph.values()
    if any(not is_duplicate_block(c) for c in codes)
    for code in codes
    if is_duplicate_block(code)
}
for table in font["cmap"].tables:
    if table.isUnicode() and table.format != 14:
        for code in removable & table.cmap.keys():
            del table.cmap[code]

font.save(target)
print(f"移除 {len(removable)} 個重複對應")
