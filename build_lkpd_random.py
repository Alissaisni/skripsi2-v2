from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

NAVY=RGBColor(0x1E,0x3A,0x5F); BLUE=RGBColor(0x2E,0x86,0xAB)
WHITE=RGBColor(0xFF,0xFF,0xFF); DARK=RGBColor(0x1A,0x1A,0x2E)
MUTED=RGBColor(0x5A,0x6A,0x7A); LINE=RGBColor(0xB8,0xD4,0xE8)
GOLD=RGBColor(0xE8,0x8C,0x00)

def new_doc():
    doc=Document()
    s=doc.sections[0]
    s.page_width=Cm(21); s.page_height=Cm(29.7)
    s.left_margin=Cm(2.5); s.right_margin=Cm(2.5)
    s.top_margin=Cm(2); s.bottom_margin=Cm(2)
    return doc

def set_bg(cell,hex):
    tc=cell._tc; tcPr=tc.get_or_add_tcPr()
    shd=OxmlElement('w:shd')
    shd.set(qn('w:val'),'clear'); shd.set(qn('w:color'),'auto'); shd.set(qn('w:fill'),hex)
    tcPr.append(shd)

def set_borders(cell,color='CBD5E1'):
    tc=cell._tc; tcPr=tc.get_or_add_tcPr(); tcB=OxmlElement('w:tcBorders')
    for side in ['top','left','bottom','right']:
        b=OxmlElement(f'w:{side}')
        b.set(qn('w:val'),'single'); b.set(qn('w:sz'),'4'); b.set(qn('w:color'),color)
        tcB.append(b)
    tcPr.append(tcB)

def cell_p(cell,text='',bold=False,size=10,color=None,align=WD_ALIGN_PARAGRAPH.LEFT):
    p=cell.paragraphs[0]; p.alignment=align
    r=p.add_run(text); r.bold=bold; r.font.size=Pt(size)
    if color: r.font.color.rgb=color
    p.paragraph_format.space_before=Pt(3); p.paragraph_format.space_after=Pt(3)

def hdr_row(table,headers):
    for i,h in enumerate(headers):
        c=table.rows[0].cells[i]; set_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
        cell_p(c,h,bold=True,size=9,color=WHITE)

def write_row(table,ri,fixed=None,height=18):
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

def keg(doc,num,title,dark=False):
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

def instruksi(doc,text):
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

def blank(doc,n=3):
    for _ in range(n):
        p=doc.add_paragraph('_'*85); p.paragraph_format.space_after=Pt(3)
        for r in p.runs: r.font.size=Pt(10); r.font.color.rgb=LINE

def blank_code(doc,n=20):
    for i in range(n):
        p=doc.add_paragraph()
        r1=p.add_run(f'{i+1:2d}.  '); r1.font.size=Pt(9); r1.font.color.rgb=MUTED
        r2=p.add_run('_'*70); r2.font.size=Pt(9); r2.font.color.rgb=LINE
        p.paragraph_format.space_after=Pt(2)

def q(doc,num,text,lines=3):
    p=doc.add_paragraph()
    p.paragraph_format.space_after=Pt(2); p.paragraph_format.space_before=Pt(6)
    r1=p.add_run(f'{num}.  '); r1.bold=True; r1.font.size=Pt(10); r1.font.color.rgb=BLUE
    r2=p.add_run(text); r2.font.size=Pt(10); r2.font.color.rgb=DARK
    if lines>0: blank(doc,lines)

def sep(doc):
    p=doc.add_paragraph(); p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(4)
    r=p.add_run('─'*90); r.font.size=Pt(6); r.font.color.rgb=RGBColor(0xCB,0xD5,0xE1)

# ── Tabel referensi keyword ──
KONDISI = [
    'daging ada di counter',
    'daging sudah matang',
    'roti ada di counter',
    'keju ada di counter',
    'keju sudah dipotong',
]
AKSI = [
    'ambil daging dari lemari',
    'panggang daging',
    'ambil roti dari lemari',
    'ambil keju dari lemari',
    'potong keju',
    'ambil piring',
    'simpan bahan di piring',
    'antar ke pelanggan',
]

def add_ref_random(doc):
    p=doc.add_paragraph(); r=p.add_run('Referensi Keyword — Kondisi & Aksi yang bisa diketik di game')
    r.bold=True; r.font.size=Pt(10); r.font.color.rgb=DARK
    p.paragraph_format.space_after=Pt(3)
    nrows=max(len(KONDISI),len(AKSI))+1
    t=doc.add_table(rows=nrows,cols=2)
    t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    t.columns[0].width=Cm(8); t.columns[1].width=Cm(8)
    hdr_row(t,['Kondisi (untuk blok "jika")','Aksi (untuk isi blok)'])
    for ri in range(1,nrows):
        row=t.rows[ri]
        for ci,(lst) in enumerate([KONDISI,AKSI]):
            c=row.cells[ci]; set_borders(c,'CBD5E1')
            if ri-1 < len(lst):
                p2=c.paragraphs[0]
                r2=p2.add_run(lst[ri-1])
                r2.font.size=Pt(9.5); r2.font.color.rgb=DARK
                p2.paragraph_format.space_before=Pt(3); p2.paragraph_format.space_after=Pt(3)
    doc.add_paragraph()

# ════════════════════════════════
doc=new_doc()

# Header
t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(16)
c=t.rows[0].cells[0]; set_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
p0=c.paragraphs[0]; p0.paragraph_format.space_before=Pt(2)
r=p0.add_run('LEMBAR KERJA PESERTA DIDIK  ·  DISHCODE  ·  SCENE ACAK')
r.bold=True; r.font.size=Pt(8); r.font.color.rgb=RGBColor(0xB0,0xC8,0xE0); r.font.all_caps=True
p1=c.add_paragraph(); r1=p1.add_run('Nested IF — Kondisi Acak')
r1.bold=True; r1.font.size=Pt(18); r1.font.color.rgb=WHITE
p2=c.add_paragraph(); r2=p2.add_run('Materi: Percabangan Bersarang (Nested IF)')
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

# Tujuan
t_tj=doc.add_table(rows=1,cols=1); t_tj.columns[0].width=Cm(16)
ctj=t_tj.rows[0].cells[0]; set_bg(ctj,'E4F2F9'); set_borders(ctj,'A8C4D8')
ptj=ctj.paragraphs[0]; ptj.paragraph_format.space_before=Pt(2); ptj.paragraph_format.space_after=Pt(2)
rtjb=ptj.add_run('Tujuan: '); rtjb.bold=True; rtjb.font.size=Pt(10); rtjb.font.color.rgb=NAVY
rtjn=ptj.add_run('Kamu dapat menulis algoritma IF bersarang untuk menangani berbagai kemungkinan kondisi bahan secara terstruktur.')
rtjn.font.size=Pt(10); rtjn.font.color.rgb=NAVY
doc.add_paragraph()

# Petunjuk
pp=doc.add_paragraph(); rp=pp.add_run('Petunjuk umum:'); rp.bold=True; rp.font.size=Pt(10); rp.font.color.rgb=DARK
for item in [
    '1.  Buka scene Acak di game DishCode — kondisi awal setiap bahan berbeda tiap sesi.',
    '2.  Gunakan tabel referensi di bawah untuk melihat kata kunci yang bisa kamu ketik di editor kode game.',
    '3.  Tulis kode dan tekan RUN untuk menguji. Kamu boleh merevisi berkali-kali.',
]:
    pi=doc.add_paragraph(item)
    pi.paragraph_format.space_before=Pt(0); pi.paragraph_format.space_after=Pt(2)
    for run in pi.runs: run.font.size=Pt(10); run.font.color.rgb=MUTED

add_ref_random(doc)
sep(doc)

# ── Kegiatan 1 ──
keg(doc,'KEGIATAN 1','Kenali Resep dan Kondisi Awal')
instruksi(doc,'Lihat resep yang muncul dan amati kondisi setiap bahan di dapur. Catat kondisi bahan **sebelum mulai menulis kode.**')
p_res=doc.add_paragraph()
rb=p_res.add_run('Nama resep:  '); rb.bold=True; rb.font.size=Pt(10); rb.font.color.rgb=DARK
rl=p_res.add_run('_'*35); rl.font.size=Pt(10); rl.font.color.rgb=LINE
doc.add_paragraph()
t1=doc.add_table(rows=6,cols=2); t1.alignment=WD_TABLE_ALIGNMENT.LEFT; t1.autofit=False
for i,w in enumerate([Cm(5),Cm(11)]): t1.columns[i].width=w
hdr_row(t1,['Nama Bahan','Kondisi awal bahan ini (yang kamu lihat di dapur)'])
for ri in range(1,6): write_row(t1,ri,height=16)
doc.add_paragraph(); sep(doc)

# ── Kegiatan 2 ──
keg(doc,'KEGIATAN 2','Tulis Algoritma IF Bersarang')
instruksi(doc,'Tulis kode if bersarang kamu di bawah ini sebelum mengetiknya di game. Gunakan **"jika"** untuk kondisi dan **"jika tidak"** untuk blok else.\n\nGunakan indentasi (spasi/tab) untuk menunjukkan blok yang bersarang.')
blank_code(doc,22)
doc.add_paragraph(); sep(doc)

# ── Kegiatan 3 ──
keg(doc,'KEGIATAN 3','Analisis Algoritma')
instruksi(doc,'Perhatikan kode yang kamu tulis di Kegiatan 2. Jawab pertanyaan berikut.')
q(doc,'1','Kondisi pertama yang kamu cek adalah apa? Mengapa kamu memilih kondisi itu sebagai yang pertama?',lines=3)
q(doc,'2','Apakah ada kondisi yang baru bisa dicek setelah kondisi sebelumnya terpenuhi? Berikan contohnya!',lines=3)
q(doc,'3','Untuk kondisi "jika tidak" (ELSE) di setiap level, aksi apa yang kamu tulis? Mengapa aksi itu yang dipilih?',lines=3)
q(doc,'4','Jika kondisi awal bahan di scene acak berubah (misalnya daging sudah ada di counter), apakah algoritma yang kamu tulis perlu diubah? Mengapa?',lines=3)
sep(doc)

# ── Kegiatan 4 ──
keg(doc,'KEGIATAN 4','Bandingkan dengan Teman')
instruksi(doc,'Minta teman yang mendapatkan kondisi awal berbeda untuk menunjukkan algoritmanya. Bandingkan dengan milikmu.')
t4=doc.add_table(rows=5,cols=3); t4.alignment=WD_TABLE_ALIGNMENT.LEFT; t4.autofit=False
for i,w in enumerate([Cm(4.5),Cm(5.5),Cm(6)]): t4.columns[i].width=w
hdr_row(t4,['Kondisi awal (bahan)','Baris kode yang kamu tulis','Baris kode teman (jika berbeda)'])
for ri in range(1,5): write_row(t4,ri,height=18)
doc.add_paragraph()
q(doc,'1','Apakah bagian kode tertentu sama meskipun kondisi awal berbeda? Bagian mana?',lines=3)
q(doc,'2','Apakah keseluruhan struktur if bersarang kalian sama? Apa yang dapat kamu simpulkan dari ini?',lines=3)
sep(doc)

# ── Refleksi ──
keg(doc,'REFLEKSI','Apa yang Kamu Pelajari?',dark=True)
q(doc,'1','Apa bedanya IF tunggal (Level 2) dengan IF bersarang (scene ini)? Kapan IF bersarang diperlukan?',lines=3)
q(doc,'2','Urutan pengecekan kondisi mempengaruhi alur program. Berikan contoh urutan yang salah dan jelaskan apa yang akan terjadi!',lines=3)
q(doc,'3','Berikan satu contoh dari kehidupan sehari-hari yang membutuhkan IF bersarang untuk membuat keputusan!',lines=3)

doc.save('/Users/alissais/skripsi2/LKPD_DishCode_Random_v2.docx')
print('Saved: LKPD_DishCode_Random_v2.docx')
