from pathlib import Path
from openpyxl import Workbook
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH
from pptx import Presentation
import io, zipfile

src = Path(__file__).resolve().parents[1]
templates = src / "Templates"
examples = src / "QA" / "Examples"
for p in (templates, examples):
    p.mkdir(exist_ok=True)


def save(obj, p):
    out = io.BytesIO()
    obj.save(out)
    with zipfile.ZipFile(out) as f, zipfile.ZipFile(p, "w", zipfile.ZIP_DEFLATED) as z:
        for entry in f.namelist():
            data = f.read(entry)
            if entry == "docProps/core.xml":
                data = b'<cp:coreProperties xmlns:cp="http://schemas.openxmlformats.org/package/2006/metadata/core-properties"/>'
            if entry.endswith(".rels"):
                assert b'TargetMode="External"' not in data
            z.writestr(entry, data)


save(Workbook(), templates / "blank.xlsx")
save(Document(), templates / "blank.docx")


def deck(steps):
    obj = Presentation()
    slide = obj.slides.add_slide(obj.slide_layouts[0])
    if steps:
        slide.shapes.title.text = "今天学了什么"
    if steps > 1:
        slide = obj.slides.add_slide(obj.slide_layouts[1])
        if steps > 2:
            slide.shapes.title.text = "我的第一个练习"
    return obj


save(deck(0), templates / "blank.pptx")
for i in range(1, 4):
    save(deck(i), examples / f"slides{i}.pptx")
    d = Document()
    p = d.add_paragraph()
    r = p.add_run("我的学习计划")
    if i >= 2:
        r.bold = True
    if i >= 3:
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    save(d, examples / f"bold{i}.docx")
for i in range(1, 6):
    x = Workbook()
    s = x.active
    s["A1"] = 8
    if i >= 2:
        s["B1"] = 4 if i == 4 else 3
    if i >= 3:
        s["C1"] = "=A1*B1" if i != 5 else 24
    save(x, examples / f"total{i}.xlsx")
for i in range(1, 5):
    x = Workbook()
    s = x.active
    s["A1"] = 5
    s["A2"] = 10 if i == 3 else 8
    s["A3"] = 12
    if i >= 2:
        s["A4"] = "=SUM(A1:A3)" if i != 4 else "=SUM(A1:A2)"
    save(x, examples / f"sum{i}.xlsx")
