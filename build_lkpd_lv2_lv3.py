from docx import Document
from docx.shared import Pt, Cm, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_ALIGN_VERTICAL, WD_TABLE_ALIGNMENT
from docx.oxml.ns import qn
from docx.oxml import OxmlElement

NAVY = RGBColor(0x1E,0x3A,0x5F); BLUE = RGBColor(0x2E,0x86,0xAB)
WHITE= RGBColor(0xFF,0xFF,0xFF); DARK = RGBColor(0x1A,0x1A,0x2E)
MUTED= RGBColor(0x5A,0x6A,0x7A); LINE = RGBColor(0xB8,0xD4,0xE8)

def new_doc():
    doc = Document()
    s = doc.sections[0]
    s.page_width=Cm(21); s.page_height=Cm(29.7)
    s.left_margin=Cm(2.5); s.right_margin=Cm(2.5)
    s.top_margin=Cm(2); s.bottom_margin=Cm(2)
    return doc

def set_cell_bg(cell, hex):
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

def add_header(doc, level, title, subtitle):
    t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(16)
    c=t.rows[0].cells[0]; set_cell_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
    p0=c.paragraphs[0]; p0.paragraph_format.space_before=Pt(2)
    r=p0.add_run('LEMBAR KERJA PESERTA DIDIK  ·  DISHCODE  ·  '+level)
    r.bold=True; r.font.size=Pt(8); r.font.color.rgb=RGBColor(0xB0,0xC8,0xE0); r.font.all_caps=True
    p1=c.add_paragraph(); r1=p1.add_run(title); r1.bold=True; r1.font.size=Pt(18); r1.font.color.rgb=WHITE
    p2=c.add_paragraph(); r2=p2.add_run(subtitle); r2.font.size=Pt(10); r2.font.color.rgb=RGBColor(0xB0,0xC8,0xE0)
    p2.paragraph_format.space_after=Pt(8); doc.add_paragraph()

def add_identity(doc):
    t=doc.add_table(rows=1,cols=3); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(6),Cm(4.5),Cm(5.5)]): t.columns[i].width=w
    for i,lbl in enumerate(['Nama','Kelas','Tanggal']):
        c=t.rows[0].cells[i]; set_borders(c,'CBD5E1'); p=c.paragraphs[0]
        r1=p.add_run(lbl.upper()+'\n'); r1.bold=True; r1.font.size=Pt(8); r1.font.color.rgb=MUTED
        r2=p.add_run('_'*30); r2.font.size=Pt(10); r2.font.color.rgb=LINE
    doc.add_paragraph()

def add_tujuan(doc, text):
    t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(16)
    c=t.rows[0].cells[0]; set_cell_bg(c,'E4F2F9'); set_borders(c,'A8C4D8')
    p=c.paragraphs[0]; p.paragraph_format.space_before=Pt(2); p.paragraph_format.space_after=Pt(2)
    rb=p.add_run('Tujuan: '); rb.bold=True; rb.font.size=Pt(10); rb.font.color.rgb=NAVY
    rn=p.add_run(text); rn.font.size=Pt(10); rn.font.color.rgb=NAVY
    doc.add_paragraph()

def add_petunjuk(doc, items):
    p=doc.add_paragraph(); r=p.add_run('Petunjuk umum:'); r.bold=True; r.font.size=Pt(10); r.font.color.rgb=DARK
    for item in items:
        pi=doc.add_paragraph(item); pi.paragraph_format.space_before=Pt(0); pi.paragraph_format.space_after=Pt(2)
        for run in pi.runs: run.font.size=Pt(10); run.font.color.rgb=MUTED

def sep(doc):
    p=doc.add_paragraph(); p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(4)
    r=p.add_run('─'*90); r.font.size=Pt(6); r.font.color.rgb=RGBColor(0xCB,0xD5,0xE1)

def keg_header(doc, num, title, dark=False):
    t=doc.add_table(rows=1,cols=2); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    t.columns[0].width=Cm(3.5); t.columns[1].width=Cm(12.5)
    c0,c1=t.rows[0].cells
    bg1='1E3A5F' if dark else 'E4F2F9'
    set_cell_bg(c0,'2E86AB'); set_cell_bg(c1,bg1)
    for c in [c0,c1]: set_borders(c,'2E86AB')
    c0.vertical_alignment=WD_ALIGN_VERTICAL.CENTER; c1.vertical_alignment=WD_ALIGN_VERTICAL.CENTER
    cell_p(c0,num,bold=True,size=9,color=WHITE,align=WD_ALIGN_PARAGRAPH.CENTER)
    cell_p(c1,title,bold=True,size=11,color=WHITE if dark else NAVY)
    doc.add_paragraph()

def instruksi(doc, text):
    t=doc.add_table(rows=1,cols=1); t.columns[0].width=Cm(15.5)
    cell=t.rows[0].cells[0]; set_cell_bg(cell,'EAF4FB')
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

def q(doc, num, text, lines=3):
    p=doc.add_paragraph(); p.paragraph_format.space_after=Pt(2); p.paragraph_format.space_before=Pt(6)
    r1=p.add_run(f'{num}.  '); r1.bold=True; r1.font.size=Pt(10); r1.font.color.rgb=BLUE
    r2=p.add_run(text); r2.font.size=Pt(10); r2.font.color.rgb=DARK
    if lines>0: blank(doc, lines)

def hdr_row(table, headers):
    for i,h in enumerate(headers):
        c=table.rows[0].cells[i]; set_cell_bg(c,'1E3A5F'); set_borders(c,'1E3A5F')
        cell_p(c,h,bold=True,size=9,color=WHITE)

def write_row(table, ri, fixed=None, height=18):
    row=table.rows[ri]
    start=0
    if fixed:
        for i,txt in enumerate(fixed):
            c=row.cells[i]; set_cell_bg(c,'EAF4FB'); set_borders(c,'CBD5E1')
            cell_p(c,txt,bold=True,size=10,color=NAVY,align=WD_ALIGN_PARAGRAPH.CENTER)
            c.vertical_alignment=WD_ALIGN_VERTICAL.CENTER
        start=len(fixed)
    for ci in range(start,len(row.cells)):
        c=row.cells[ci]; set_borders(c,'CBD5E1')
        p=c.paragraphs[0]; p.add_run('\n')
        p.paragraph_format.space_before=Pt(4); p.paragraph_format.space_after=Pt(height)

def resep_field(doc):
    p=doc.add_paragraph()
    rb=p.add_run('Resep yang harus dibuat:  '); rb.bold=True; rb.font.size=Pt(10); rb.font.color.rgb=DARK
    rl=p.add_run('_'*35); rl.font.size=Pt(10); rl.font.color.rgb=LINE
    doc.add_paragraph()


# ══════════════════════════════════════════
#  LEVEL 2 — IF
# ══════════════════════════════════════════
def build_lv2():
    doc=new_doc()
    add_header(doc,'LEVEL 2','Menyusun Blok Logika','Materi: Percabangan (IF)')
    add_identity(doc)
    add_tujuan(doc,'Setelah menyelesaikan lembar kerja ini, kamu dapat mengidentifikasi kondisi dan aksi yang tepat untuk setiap langkah menyiapkan pesanan.')
    add_petunjuk(doc,[
        '1.  Mainkan Level 2 sambil mengisi lembar kerja ini.',
        '2.  Isi tabel di Kegiatan 2 setiap kali kamu menyelesaikan satu langkah.',
        '3.  Perhatikan pola yang muncul di setiap langkah.',
    ])
    sep(doc)

    # K1
    keg_header(doc,'KEGIATAN 1','Kenali Pesananmu')
    instruksi(doc,'Lihat resep yang muncul di layar game. Tuliskan bahan-bahan yang harus disiapkan secara berurutan dan apa yang perlu dilakukan untuk setiap bahan.')
    resep_field(doc)
    t=doc.add_table(rows=5,cols=3); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(2),Cm(5),Cm(9)]): t.columns[i].width=w
    hdr_row(t,['Urutan','Nama Bahan','Yang perlu dilakukan untuk bahan ini'])
    for ri in range(1,5): write_row(t,ri,fixed=[str(ri)],height=16)
    doc.add_paragraph(); sep(doc)

    # K2
    keg_header(doc,'KEGIATAN 2','Isi Blok IF dan AKSI')
    instruksi(doc,'Untuk setiap langkah dalam game, tuliskan apa yang kamu isi di blok **IF** dan blok **AKSI** sebelum menekan tombol RUN. Isi satu baris per langkah.\n\n💡 **Blok IF** diisi dengan kondisi yang harus terpenuhi terlebih dahulu. **Blok AKSI** diisi dengan tindakan yang dilakukan jika kondisi tersebut benar.')
    t=doc.add_table(rows=13,cols=4); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(1.5),Cm(5.5),Cm(5.5),Cm(3)]): t.columns[i].width=w
    hdr_row(t,['No.','Blok IF\n(kondisi yang kamu tulis)','Blok AKSI\n(aksi yang kamu tulis)','Berhasil?\n(✓ / ✗)'])
    for ri in range(1,13): write_row(t,ri,fixed=[str(ri)],height=14)
    doc.add_paragraph(); sep(doc)

    # K3
    keg_header(doc,'KEGIATAN 3','Temukan Polanya')
    instruksi(doc,'Perhatikan tabel yang sudah kamu isi di Kegiatan 2. Jawab pertanyaan berikut berdasarkan apa yang kamu amati.')
    q(doc,'1','Perhatikan kolom "Blok IF". Apa yang selalu ada sebelum sebuah aksi bisa dilakukan?',lines=3)
    q(doc,'2','Mengapa kondisi harus dicek terlebih dahulu sebelum melakukan aksi? Apa yang terjadi jika kamu langsung bertindak tanpa mengecek kondisi?',lines=3)
    q(doc,'3','Apakah kamu menemukan pola yang sama di setiap langkah? Coba jelaskan pola tersebut dengan kata-katamu sendiri!',lines=3)
    q(doc,'4','Ada tidak langkah yang kondisinya bergantung pada langkah sebelumnya? Berikan contohnya!',lines=3)
    sep(doc)

    # K4
    keg_header(doc,'KEGIATAN 4','Bandingkan dengan Teman')
    instruksi(doc,'Tanyakan kepada teman blok IF apa yang mereka tulis untuk langkah yang sama. Apakah ada yang berbeda?')
    t=doc.add_table(rows=5,cols=3); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(2.5),Cm(6.5),Cm(7)]): t.columns[i].width=w
    hdr_row(t,['Langkah','Blok IF yang kamu tulis','Blok IF yang teman tulis'])
    for ri in range(1,5): write_row(t,ri,fixed=[str(ri)],height=14)
    doc.add_paragraph()
    q(doc,'1','Jika ada perbedaan, apakah keduanya diterima oleh game? Apa artinya itu?',lines=3)
    sep(doc)

    # Refleksi
    keg_header(doc,'REFLEKSI','Apa yang Kamu Pelajari?',dark=True)
    q(doc,'1','Jika kondisi di blok IF tidak terpenuhi, apa yang terjadi di game? Apa yang harus kamu lakukan?',lines=2)
    q(doc,'2','Menurut kamu, apakah game ini bisa berjalan jika tidak ada blok IF sama sekali? Mengapa?',lines=3)
    q(doc,'3','Berikan satu contoh dari kehidupan sehari-hari yang menggunakan pola "jika [kondisi], maka [lakukan aksi]"!',lines=3)

    doc.save('/Users/alissais/skripsi2/LKPD_DishCode_Level2_IF.docx')
    print('Saved: LKPD_DishCode_Level2_IF.docx')


# ══════════════════════════════════════════
#  LEVEL 3 — IF-ELSE
# ══════════════════════════════════════════
REF_LV3 = [
    ('daging',  'belum ada  ·  belum matang  ·  sudah matang',
                'ambil di lemari  ·  panggang daging  ·  lanjut ke bahan berikutnya  ·  siapkan bahan dulu'),
    ('tomat',   'belum ada  ·  belum dipotong  ·  sudah dipotong',
                'ambil di lemari  ·  potong tomat  ·  lanjut ke bahan berikutnya  ·  siapkan bahan dulu'),
    ('kol',     'belum ada  ·  belum dipotong  ·  sudah dipotong',
                'ambil di lemari  ·  potong kol  ·  lanjut ke bahan berikutnya  ·  siapkan bahan dulu'),
    ('keju',    'belum ada  ·  belum dipotong  ·  sudah dipotong',
                'ambil di lemari  ·  potong keju  ·  lanjut ke bahan berikutnya  ·  siapkan bahan dulu'),
    ('roti',    'belum ada  ·  sudah ada',
                'ambil di lemari  ·  lanjut ke bahan berikutnya  ·  siapkan bahan dulu'),
    ('piring',  'sudah diambil',
                'simpan bahan di piring  ·  ambil piring dulu'),
    ('bahan',   'sudah siap  ·  lengkap di piring',
                'ambil piring  ·  simpan bahan di piring  ·  antar ke pelanggan  ·  siapkan bahan dulu  ·  simpan bahan di piring dulu'),
]

def add_ref_lv3(doc):
    p=doc.add_paragraph(); r=p.add_run('Referensi Dropdown')
    r.bold=True; r.font.size=Pt(10); r.font.color.rgb=DARK
    p.paragraph_format.space_after=Pt(3)
    t=doc.add_table(rows=len(REF_LV3)+1,cols=3)
    t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(2),Cm(6.5),Cm(7.5)]): t.columns[i].width=w
    hdr_row(t,['Kategori','Pilihan Kondisi','Pilihan Aksi (THEN atau ELSE)'])
    for ri,(kat,cond,aksi) in enumerate(REF_LV3,1):
        row=t.rows[ri]
        c0,c1,c2=row.cells
        set_cell_bg(c0,'EAF4FB'); set_borders(c0,'CBD5E1')
        cell_p(c0,kat,bold=True,size=9,color=NAVY,align=WD_ALIGN_PARAGRAPH.CENTER)
        c0.vertical_alignment=WD_ALIGN_VERTICAL.CENTER
        for c,txt in [(c1,cond),(c2,aksi)]:
            set_borders(c,'CBD5E1')
            p2=c.paragraphs[0]; p2.paragraph_format.space_before=Pt(3); p2.paragraph_format.space_after=Pt(3)
            r2=p2.add_run(txt); r2.font.size=Pt(8.5); r2.font.color.rgb=DARK
    doc.add_paragraph()

def build_lv3():
    doc=new_doc()
    add_header(doc,'LEVEL 3','Menyusun IF dan ELSE','Materi: Percabangan (IF-ELSE)')
    add_identity(doc)
    add_tujuan(doc,'Setelah menyelesaikan lembar kerja ini, kamu dapat menentukan aksi yang tepat untuk dua kemungkinan kondisi: kondisi terpenuhi (THEN) dan kondisi tidak terpenuhi (ELSE).')
    add_petunjuk(doc,[
        '1.  Mainkan Level 3 DishCode sambil mengisi lembar kerja ini.',
        '2.  Gunakan tabel referensi di bawah untuk melihat pilihan yang tersedia di dropdown.',
        '3.  Tentukan sendiri urutan dan logika yang kamu pilih.',
    ])
    add_ref_lv3(doc)
    sep(doc)

    # K1
    keg_header(doc,'KEGIATAN 1','Kenali Pesanan dan Kondisi Awal')
    instruksi(doc,'Lihat resep yang muncul dan amati kondisi setiap bahan yang tampil di game. Tuliskan bahan-bahan dan kondisi awalnya **sebelum memilih dropdown apapun.**')
    resep_field(doc)
    t=doc.add_table(rows=6,cols=2); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(5),Cm(11)]): t.columns[i].width=w
    hdr_row(t,['Nama Bahan','Kondisi awal bahan ini (yang kamu lihat di game)'])
    for ri in range(1,6): write_row(t,ri,height=16)
    doc.add_paragraph(); sep(doc)

    # K2
    keg_header(doc,'KEGIATAN 2','Isi IF, THEN, dan ELSE')
    instruksi(doc,'Untuk setiap keputusan yang kamu buat di game, tuliskan kondisi yang dicek (IF), aksi jika **terpenuhi** (THEN), dan aksi jika **tidak terpenuhi** (ELSE).\n\nKolom **"Bahan"** diisi dengan nama bahan yang sedang kamu cek kondisinya.')
    t=doc.add_table(rows=11,cols=4); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(2),Cm(4.5),Cm(4.5),Cm(5)]): t.columns[i].width=w
    hdr_row(t,['Bahan','Kondisi yang dicek\n(IF)','Jika terpenuhi\n(THEN)','Jika tidak terpenuhi\n(ELSE)'])
    for ri in range(1,11): write_row(t,ri,height=18)
    doc.add_paragraph(); sep(doc)

    # K3
    keg_header(doc,'KEGIATAN 3','Bandingkan dengan Level 2')
    instruksi(doc,'Di Level 2, setiap langkah hanya punya blok IF dan AKSI. Di Level 3, ada tambahan blok ELSE. Pikirkan apa perbedaannya.')
    q(doc,'1','Di Level 2, apa yang terjadi jika kondisi di blok IF tidak terpenuhi? Apa yang bisa kamu lakukan saat itu?',lines=3)
    q(doc,'2','Di Level 3, ada blok ELSE. Kapan ELSE dijalankan? Apa fungsinya?',lines=3)
    q(doc,'3','Menurut kamu, mana yang lebih lengkap: hanya IF saja, atau IF dengan ELSE? Dalam situasi apa ELSE sangat diperlukan?',lines=3)
    q(doc,'4','Apakah ada langkah di Kegiatan 2 di mana aksi ELSE-nya sama untuk semua bahan yang berbeda? Mengapa bisa sama?',lines=3)
    sep(doc)

    # K4
    keg_header(doc,'KEGIATAN 4','Bandingkan dengan Teman')
    instruksi(doc,'Tanyakan kepada teman pilihan THEN dan ELSE yang mereka buat untuk langkah yang sama.')
    t=doc.add_table(rows=5,cols=4); t.alignment=WD_TABLE_ALIGNMENT.LEFT; t.autofit=False
    for i,w in enumerate([Cm(1.8),Cm(4.7),Cm(4.5),Cm(5)]): t.columns[i].width=w
    hdr_row(t,['Langkah','Kondisi (IF)','THEN kamu / THEN teman','ELSE kamu / ELSE teman'])
    for ri in range(1,5): write_row(t,ri,fixed=[str(ri)],height=18)
    doc.add_paragraph()
    q(doc,'1','Apakah THEN dan ELSE yang kamu pilih sama dengan teman? Jika berbeda, apakah keduanya diterima game?',lines=3)
    sep(doc)

    # Refleksi
    keg_header(doc,'REFLEKSI','Apa yang Kamu Pelajari?',dark=True)
    q(doc,'1','Apa perbedaan utama antara cara kerja Level 2 dan Level 3 dalam membuat keputusan?',lines=3)
    q(doc,'2','Berikan contoh dari kehidupan sehari-hari yang menggunakan pola "jika [kondisi], maka [aksi A]; jika tidak, maka [aksi B]"!',lines=3)
    q(doc,'3','Mengapa penting untuk selalu memikirkan kemungkinan "jika tidak" saat membuat sebuah keputusan?',lines=3)

    doc.save('/Users/alissais/skripsi2/LKPD_DishCode_Level3_IF_ELSE.docx')
    print('Saved: LKPD_DishCode_Level3_IF_ELSE.docx')


build_lv2()
build_lv3()
