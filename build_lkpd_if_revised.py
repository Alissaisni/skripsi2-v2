from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

NAVY=RGBColor(0x1E,0x3A,0x5F); BLUE=RGBColor(0x2E,0x86,0xAB)
WHITE=RGBColor(0xFF,0xFF,0xFF); DARK=RGBColor(0x1A,0x1A,0x2E)
MUTED=RGBColor(0x5A,0x6A,0x7A); LINE=RGBColor(0xB8,0xD4,0xE8)

def new_doc():
    doc=Document()
    s=doc.sections[0]
    s.page_width=Cm(21); s.page_height=Cm(29.7)
    s.left_margin=Cm(2.5); s.right_margin=Cm(2.5)
    s.top_margin=Cm(2); s.bottom_margin=Cm(2)
    return doc

def set_bg(cell, hex):
    tc=cell._tc; tcPr=tc.get_or_add_tcPr()
    shd=OxmlElement('w:shd')
    shd.set(qn('w:val'),'clear'); shd.set(qn('w:color'),'auto'); shd.set(qn('w:fill'),hex)
    tcPr.append(shd)

def set_borders(cell, color='CBD5E1'):
    tc=cell._tc; tcPr=tc.get_or_add_tcPr(); tcB=OxmlElement('w:tcBorders')
    for side in ['top','left','bottom','right']:
        b=OxmlElement(f'w:{side}')
        b.set(qn('w:val'),'single'); b.set(qn('w:sz'),'4'); b.set(qn('w:color'),color)
        tcB.append(b)
    tcPr.append(tcB)

def cell_p(cell, text='', bold=False, size=10, color=None, align=WD_ALIGN_PARAGRAPH.LEFT):
    p=cell.paragraphs[0]; p.alignment=align
    r=p.add_run(text); r.bold=bold; r.font.size=Pt(size)
    if color: r.font.color.rgb=color
    p.paragraph_format.space_before=Pt(3); p.paragraph_format.space_after=Pt(3)

def hdr_row(table, headers):
    for i,h in enumerate(headers):
        c=table.rows[0].cells[i]; set_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
        cell_p(c,h,bold=True,size=9,color=WHITE)

def write_row(table, ri, fixed=None, height=18):
    row=table.rows[ri]; start=0
    if fixed:
        for i,txt in enumerate(fixed):
            c=row.cells[i]; set_bg(c,'EAF4FB'); set_borders(c,'CBD5E1')
            cell_p(c,txt,bold=True,size=10,color=NAVY,align=WD_ALIGN_PARAGRAPH.CENTER)
            c.vertical_alignment=WD_ALIGN_VERTICAL.CENTER
        start=len(fixed)
    for ci in range(start,len(row.cells)):
        c=row.cells[ci]; set_borders(c,'CBD5E1')
        p=c.paragraphs[0]; p.add_run('\n')
        p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(height)

def keg(doc, num, title, dark=False):
    t=doc.add_table(rows=1,cols=2); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    t.columns[0].width=Cm(3.8); t.columns[1].width=Cm(12.2)
    c0,c1=t.rows[0].cells
    bg='1E3A5F' if dark else 'E4F2F9'
    set_bg(c0,'2E86AB'); set_bg(c1,bg)
    for c in [c0,c1]: set_borders(c,'2E86AB')
    c0.vertical_alignment=WD_ALIGN_VERTICAL.CENTER; c1.vertical_alignment=WD_ALIGN_VERTICAL.CENTER
    cell_p(c0,num,bold=True,size=9,color=WHITE,align=WD_ALIGN_PARAGRAPH.CENTER)
    cell_p(c1,title,bold=True,size=11,color=WHITE if dark else NAVY)
    doc.add_paragraph()

def instruksi(doc, text):
    t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(15.5)
    cell=t.rows[0].cells[0]; set_bg(cell,'EAF4FB')
    tc=cell._tc; tcPr=tc.get_or_add_tcPr(); tcB=OxmlElement('w:tcBorders')
    for side in ['top','right','bottom']:
        b=OxmlElement(f'w:{side}'); b.set(qn('w:val'),'none'); b.set(qn('w:sz'),'0'); b.set(qn('w:color'),'auto'); tcB.append(b)
    lft=OxmlElement('w:left'); lft.set(qn('w:val'),'single'); lft.set(qn('w:sz'),'12'); lft.set(qn('w:color'),'2E86AB'); tcB.append(lft); tcPr.append(tcB)
    p=cell.paragraphs[0]
    for i,part in enumerate(text.split('**')):
        if part:
            r=p.add_run(part); r.bold=(i%2==1); r.font.size=Pt(10); r.font.color.rgb=MUTED
    doc.add_paragraph()

def blank(doc, n=3):
    for _ in range(n):
        p=doc.add_paragraph('_'*85); p.paragraph_format.space_after=Pt(3)
        for r in p.runs: r.font.size=Pt(10); r.font.color.rgb=LINE

def q(doc, num, text, lines=3, sub=False):
    p=doc.add_paragraph()
    p.paragraph_format.space_after=Pt(2); p.paragraph_format.space_before=Pt(6)
    if sub: p.paragraph_format.left_indent=Cm(0.5)
    r1=p.add_run(f'{num}.  '); r1.bold=True; r1.font.size=Pt(10); r1.font.color.rgb=BLUE
    r2=p.add_run(text); r2.font.size=Pt(10); r2.font.color.rgb=DARK
    if lines>0: blank(doc, lines)

def sep(doc):
    p=doc.add_paragraph(); p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(4)
    r=p.add_run('─'*90); r.font.size=Pt(6); r.font.color.rgb=RGBColor(0xCB,0xD5,0xE1)

def resep_field(doc):
    p=doc.add_paragraph()
    rb=p.add_run('Nama resep:  '); rb.bold=True; rb.font.size=Pt(10); rb.font.color.rgb=DARK
    rl=p.add_run('_'*35); rl.font.size=Pt(10); rl.font.color.rgb=LINE
    doc.add_paragraph()

# ════════════════════════════════
doc=new_doc()

# Header
t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(16)
c=t.rows[0].cells[0]; set_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
p0=c.paragraphs[0]; p0.paragraph_format.space_before=Pt(2)
r=p0.add_run('LEMBAR KERJA PESERTA DIDIK  ·  DISHCODE  ·  LEVEL 2')
r.bold=True; r.font.size=Pt(8); r.font.color.rgb=RGBColor(0xB0,0xC8,0xE0); r.font.all_caps=True
p1=c.add_paragraph(); r1=p1.add_run('Blok Logika IF')
r1.bold=True; r1.font.size=Pt(18); r1.font.color.rgb=WHITE
p2=c.add_paragraph(); r2=p2.add_run('Materi: Percabangan (IF)')
r2.font.size=Pt(10); r2.font.color.rgb=RGBColor(0xB0,0xC8,0xE0); p2.paragraph_format.space_after=Pt(8)
doc.add_paragraph()

# Identitas
t_id=doc.add_table(rows=1,cols=3); t_id.alignment=WD_TABLE_ALIGNMENT.LEFT; t_id.autofit=False
for i,w in enumerate([Cm(6),Cm(4),Cm(6)]): t_id.columns[i].width=w
for i,lbl in enumerate(['Nama','Kelompok','Kelas']):
    c=t_id.rows[0].cells[i]; set_borders(c,'CBD5E1'); p=c.paragraphs[0]
    r1=p.add_run(lbl.upper()+'\n'); r1.bold=True; r1.font.size=Pt(8); r1.font.color.rgb=MUTED
    r2=p.add_run('_'*30); r2.font.size=Pt(10); r2.font.color.rgb=LINE
doc.add_paragraph()

# Petunjuk
t_p=doc.add_table(rows=1,cols=1); t_p.columns[0].width=Cm(16)
cp=t_p.rows[0].cells[0]; set_bg(cp,'E4F2F9'); set_borders(cp,'A8C4D8')
pp=cp.paragraphs[0]; pp.paragraph_format.space_before=Pt(2)
rpb=pp.add_run('Petunjuk'); rpb.bold=True; rpb.font.size=Pt(10); rpb.font.color.rgb=NAVY
for item in [
    '1.  Buka game DishCode.',
    '2.  Perhatikan resep yang muncul sebelum mulai menyusun blok.',
    '3.  Setiap langkah: drag blok IF dan AKSI ke area susun, ketik isinya, lalu tekan RUN.',
    '4.  Jawab pertanyaan di bawah ini selama dan setelah bermain.',
]:
    pi=cp.add_paragraph(item); pi.paragraph_format.space_before=Pt(0); pi.paragraph_format.space_after=Pt(2)
    for run in pi.runs: run.font.size=Pt(10); run.font.color.rgb=MUTED
doc.add_paragraph(); sep(doc)

# ── Kegiatan 1 ──
keg(doc,'KEGIATAN 1','Membaca Masalah')
instruksi(doc,'Lihat resep yang muncul di layar game. Tuliskan semua bahan yang dibutuhkan dan apa yang perlu dilakukan untuk setiap bahan.')
resep_field(doc)
t1=doc.add_table(rows=6,cols=3); t1.alignment=WD_TABLE_ALIGNMENT.LEFT; t1.autofit=False
for i,w in enumerate([Cm(1.8),Cm(5.2),Cm(9)]): t1.columns[i].width=w
hdr_row(t1,['No','Bahan','Yang perlu dilakukan untuk bahan ini'])
for ri in range(1,6): write_row(t1,ri,fixed=[str(ri)],height=14)
doc.add_paragraph(); sep(doc)

# ── Kegiatan 2 ──
keg(doc,'KEGIATAN 2','Menyusun dan Mencatat')
instruksi(doc,'Untuk setiap langkah, **tulis isi blok IF dan AKSI terlebih dahulu** sebelum memasukkannya ke game. Setelah menekan RUN, catat hasilnya.\n\n💡 Kolom **"Alasannya"** diisi dengan alasan mengapa kamu memilih kondisi dan aksi tersebut.')
t2=doc.add_table(rows=13,cols=5); t2.alignment=WD_TABLE_ALIGNMENT.LEFT; t2.autofit=False
for i,w in enumerate([Cm(1.2),Cm(3.8),Cm(3.8),Cm(4.5),Cm(2.3)]): t2.columns[i].width=w
hdr_row(t2,['No','Blok IF\n(kondisi)','Blok AKSI\n(aksi)','Alasannya','Benar /\nSalah'])
for ri in range(1,13): write_row(t2,ri,fixed=[str(ri)],height=16)
doc.add_paragraph(); sep(doc)

# ── Kegiatan 3 ──
keg(doc,'KEGIATAN 3','Mengamati Pola')
instruksi(doc,'Perhatikan tabel yang sudah kamu isi di Kegiatan 2. Jawab berdasarkan apa yang kamu amati.')
q(doc,'1','Apa yang kamu perhatikan dari urutan kondisi yang kamu tulis? Apakah ada urutan tertentu yang harus diikuti?',lines=3)
q(doc,'2','Apakah kondisi di langkah berikutnya berhubungan dengan aksi yang dilakukan di langkah sebelumnya? Berikan contohnya!',lines=3)
q(doc,'3','Dari seluruh langkah yang kamu isi, tuliskan satu pola umum yang kamu temukan menggunakan format:',lines=0)
p=doc.add_paragraph()
p.paragraph_format.left_indent=Cm(0.5); p.paragraph_format.space_after=Pt(4)
r=p.add_run('"Jika _______________________, maka _______________________."')
r.italic=True; r.font.size=Pt(10); r.font.color.rgb=DARK
doc.add_paragraph(); sep(doc)

# ── Kegiatan 4 ──
keg(doc,'KEGIATAN 4','Mencoba dan Mengamati')
instruksi(doc,'Jawab pertanyaan berikut berdasarkan pengalamanmu saat bermain.')
q(doc,'1','Apa yang terjadi saat RUN berhasil? Apa yang bisa kamu lakukan selanjutnya?',lines=2)
q(doc,'2','Apa yang terjadi jika kondisi atau aksi yang kamu tulis salah?',lines=2)
q(doc,'3','Jika ada langkah yang salah, tuliskan apa yang kamu ubah:',lines=0)
t4=doc.add_table(rows=4,cols=3); t4.alignment=WD_TABLE_ALIGNMENT.LEFT; t4.autofit=False
for i,w in enumerate([Cm(2),Cm(6.5),Cm(7)]): t4.columns[i].width=w
hdr_row(t4,['Langkah','Yang salah sebelumnya','Yang kamu ubah dan mengapa'])
for ri in range(1,4): write_row(t4,ri,fixed=[str(ri)],height=16)
doc.add_paragraph(); sep(doc)

# ── Kegiatan 5 / Refleksi ──
keg(doc,'KEGIATAN 5','Refleksi',dark=True)
q(doc,'1','Mengapa karakter perlu blok IF sebelum melakukan aksi? Apa yang terjadi jika langsung aksi tanpa cek kondisi?',lines=3)
q(doc,'2','Apa yang terjadi jika urutan blok IF diacak? Coba berikan contoh urutan yang salah dan jelaskan dampaknya!',lines=3)
q(doc,'3','Berikan satu contoh pola "cek kondisi → aksi" dari kehidupan sehari-hari!',lines=3)
q(doc,'4','Apa yang kamu pelajari tentang cara komputer mengambil keputusan dari permainan ini?',lines=3)

doc.save('/Users/alissais/skripsi2/LKPD_DishCode_Level2_IF_revised.docx')
print('Saved: LKPD_DishCode_Level2_IF_revised.docx')
