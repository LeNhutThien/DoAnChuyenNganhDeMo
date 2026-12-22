using Microsoft.EntityFrameworkCore;
using webTraCuuSanPhamAnToan.Models.Entities;

namespace webTraCuuSanPhamAnToan.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<VaiTro> VaiTros => Set<VaiTro>();
    public DbSet<TaiKhoan> TaiKhoans => Set<TaiKhoan>();
    public DbSet<HoSoNguoiDung> HoSoNguoiDungs => Set<HoSoNguoiDung>();
    public DbSet<DiUng> DiUngs => Set<DiUng>();
    public DbSet<NguoiDungDiUng> NguoiDungDiUngs => Set<NguoiDungDiUng>();
    public DbSet<LoaiSanPham> LoaiSanPhams => Set<LoaiSanPham>();
    public DbSet<DanhMuc> DanhMucs => Set<DanhMuc>();
    public DbSet<SanPham> SanPhams => Set<SanPham>();
    public DbSet<ThanhPhan> ThanhPhans => Set<ThanhPhan>();
    public DbSet<TenGoiKhac> TenGoiKhacs => Set<TenGoiKhac>();
    public DbSet<SanPhamThanhPhan> SanPhamThanhPhans => Set<SanPhamThanhPhan>();
    public DbSet<QuyTacCanhBao> QuyTacCanhBaos => Set<QuyTacCanhBao>();
    public DbSet<LichSuQuet> LichSuQuets => Set<LichSuQuet>();
    public DbSet<KetQuaPhanTich> KetQuaPhanTichs => Set<KetQuaPhanTich>();
    public DbSet<ChiTietCanhBao> ChiTietCanhBaos => Set<ChiTietCanhBao>();
    public DbSet<SanPhamYeuThich> SanPhamYeuThichs => Set<SanPhamYeuThich>();
    public DbSet<DongGopSanPham> DongGopSanPhams => Set<DongGopSanPham>();
    public DbSet<HinhAnhSanPham> HinhAnhSanPhams => Set<HinhAnhSanPham>();
    public DbSet<KiemDuyet> KiemDuyets => Set<KiemDuyet>();
    public DbSet<DiUngThanhPhan> DiUngThanhPhans => Set<DiUngThanhPhan>();
    public DbSet<DoiTuongCanhBao> DoiTuongCanhBaos => Set<DoiTuongCanhBao>();
    public DbSet<QuyTacDoiTuong> QuyTacDoiTuongs => Set<QuyTacDoiTuong>();
    public DbSet<NguoiDungDoiTuong> NguoiDungDoiTuongs => Set<NguoiDungDoiTuong>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<VaiTro>(e =>
        {
            e.ToTable("VAI_TRO"); e.HasKey(x => x.MaVaiTro);
            e.Property(x => x.MaVaiTro).ValueGeneratedOnAdd();
            e.Property(x => x.TenVaiTro).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.TenVaiTro).IsUnique();
        });
        modelBuilder.Entity<TaiKhoan>(e =>
        {
            e.ToTable("TAI_KHOAN"); e.HasKey(x => x.MaTaiKhoan);
            e.Property(x => x.MaTaiKhoan).ValueGeneratedOnAdd();
            e.Property(x => x.HoTen).HasMaxLength(100).IsRequired();
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.Property(x => x.MatKhau).HasMaxLength(255).IsRequired();
            e.Property(x => x.SoDienThoai).HasMaxLength(20);
            e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.HasOne(x => x.VaiTro).WithMany(x => x.TaiKhoans).HasForeignKey(x => x.MaVaiTro).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<HoSoNguoiDung>(e =>
        {
            e.ToTable("HO_SO_NGUOI_DUNG"); e.HasKey(x => x.MaHoSo);
            e.Property(x => x.MaHoSo).ValueGeneratedOnAdd();
            e.HasIndex(x => x.MaTaiKhoan).IsUnique();
            e.HasOne(x => x.TaiKhoan).WithOne().HasForeignKey<HoSoNguoiDung>(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DiUng>(e => { e.ToTable("DI_UNG"); e.HasKey(x => x.MaDiUng); e.Property(x => x.MaDiUng).ValueGeneratedOnAdd(); e.Property(x => x.TenDiUng).HasMaxLength(150).IsRequired(); });
        modelBuilder.Entity<NguoiDungDiUng>(e =>
        {
            e.ToTable("NGUOI_DUNG_DI_UNG"); e.HasKey(x => x.MaNguoiDungDiUng); e.Property(x => x.MaNguoiDungDiUng).ValueGeneratedOnAdd();
            e.HasIndex(x => new { x.MaTaiKhoan, x.MaDiUng }).IsUnique();
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DiUng>().WithMany().HasForeignKey(x => x.MaDiUng).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<LoaiSanPham>(e => { e.ToTable("LOAI_SAN_PHAM"); e.HasKey(x => x.MaLoai); e.Property(x => x.MaLoai).ValueGeneratedOnAdd(); e.Property(x => x.TenLoai).HasMaxLength(50).IsRequired(); });
        modelBuilder.Entity<DanhMuc>(e => { e.ToTable("DANH_MUC"); e.HasKey(x => x.MaDanhMuc); e.Property(x => x.MaDanhMuc).ValueGeneratedOnAdd(); e.Property(x => x.TenDanhMuc).HasMaxLength(100).IsRequired(); e.HasOne(x => x.LoaiSanPham).WithMany().HasForeignKey(x => x.MaLoai).OnDelete(DeleteBehavior.Restrict); });
        modelBuilder.Entity<SanPham>(e =>
        {
            e.ToTable("SAN_PHAM"); e.HasKey(x => x.MaSanPham); e.Property(x => x.MaSanPham).ValueGeneratedOnAdd();
            e.Property(x => x.MaVach).HasMaxLength(50); e.Property(x => x.TenSanPham).HasMaxLength(255).IsRequired();
            e.Property(x => x.ThuongHieu).HasMaxLength(150); e.Property(x => x.NhaSanXuat).HasMaxLength(150);
            e.Property(x => x.XuatXu).HasMaxLength(100); e.Property(x => x.HinhAnh).HasMaxLength(500);
            e.Property(x => x.NguonDuLieu).HasMaxLength(50); e.Property(x => x.TrangThai).HasMaxLength(30).IsRequired();
            e.Property(x => x.TrangThaiXacMinh).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.MaVach).IsUnique().HasFilter("[MaVach] IS NOT NULL");
            e.HasOne(x => x.LoaiSanPham).WithMany().HasForeignKey(x => x.MaLoai).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.DanhMuc).WithMany().HasForeignKey(x => x.MaDanhMuc).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<ThanhPhan>(e =>
        {
            e.ToTable("THANH_PHAN"); e.HasKey(x => x.MaThanhPhan); e.Property(x => x.MaThanhPhan).ValueGeneratedOnAdd();
            e.Property(x => x.TenThanhPhan).HasMaxLength(200).IsRequired(); e.Property(x => x.TenKhoaHoc).HasMaxLength(200);
            e.Property(x => x.TenChuanHoa).HasMaxLength(200); e.Property(x => x.NhomThanhPhan).HasMaxLength(50);
            e.Property(x => x.LoaiSanPhamApDung).HasMaxLength(30); e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.TenChuanHoa);
        });
        modelBuilder.Entity<TenGoiKhac>(e =>
        {
            e.ToTable("TEN_GOI_KHAC"); e.HasKey(x => x.MaTenGoi); e.Property(x => x.MaTenGoi).ValueGeneratedOnAdd();
            e.Property(x => x.TenGoi).HasMaxLength(200).IsRequired(); e.Property(x => x.TenChuanHoa).HasMaxLength(200).IsRequired();
            e.HasIndex(x => x.TenChuanHoa); e.HasOne(x => x.ThanhPhan).WithMany(x => x.TenGoiKhacs).HasForeignKey(x => x.MaThanhPhan).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<SanPhamThanhPhan>(e =>
        {
            e.ToTable("SAN_PHAM_THANH_PHAN"); e.HasKey(x => x.MaSPTP); e.Property(x => x.MaSPTP).ValueGeneratedOnAdd();
            e.HasIndex(x => new { x.MaSanPham, x.MaThanhPhan }).IsUnique();
            e.HasOne(x => x.SanPham).WithMany(x => x.ThanhPhans).HasForeignKey(x => x.MaSanPham).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.ThanhPhan).WithMany().HasForeignKey(x => x.MaThanhPhan).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<QuyTacCanhBao>(e =>
        {
            e.ToTable("QUY_TAC_CANH_BAO"); e.HasKey(x => x.MaQuyTac); e.Property(x => x.MaQuyTac).ValueGeneratedOnAdd();
            e.Property(x => x.MucCanhBao).HasMaxLength(20).IsRequired(); e.Property(x => x.TrangThai).HasMaxLength(20).IsRequired();
            e.HasOne<ThanhPhan>().WithMany().HasForeignKey(x => x.MaThanhPhan).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LoaiSanPham>().WithMany().HasForeignKey(x => x.MaLoai).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<LichSuQuet>(e =>
        {
            e.ToTable("LICH_SU_QUET"); e.HasKey(x => x.MaLichSu); e.Property(x => x.MaLichSu).ValueGeneratedOnAdd();
            e.Property(x => x.LoaiQuet).HasMaxLength(30).IsRequired();
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.SetNull);
            e.HasOne<SanPham>().WithMany().HasForeignKey(x => x.MaSanPham).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<KetQuaPhanTich>(e =>
        {
            e.ToTable("KET_QUA_PHAN_TICH"); e.HasKey(x => x.MaKetQua); e.Property(x => x.MaKetQua).ValueGeneratedOnAdd();
            e.Property(x => x.MucTongQuan).HasMaxLength(20).IsRequired(); e.Property(x => x.DoDayDu).HasMaxLength(20).IsRequired();
            e.HasOne<LichSuQuet>().WithMany().HasForeignKey(x => x.MaLichSu).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<ChiTietCanhBao>(e =>
        {
            e.ToTable("CHI_TIET_CANH_BAO"); e.HasKey(x => x.MaChiTiet); e.Property(x => x.MaChiTiet).ValueGeneratedOnAdd();
            e.Property(x => x.TenNhanDien).HasMaxLength(200).IsRequired(); e.Property(x => x.MucCanhBao).HasMaxLength(20).IsRequired();
            e.Property(x => x.LoaiCanhBao).HasMaxLength(20).IsRequired();
            e.HasOne<KetQuaPhanTich>().WithMany().HasForeignKey(x => x.MaKetQua).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ThanhPhan>().WithMany().HasForeignKey(x => x.MaThanhPhan).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<SanPhamYeuThich>(e =>
        {
            e.ToTable("SAN_PHAM_YEU_THICH"); e.HasKey(x => x.MaYeuThich); e.Property(x => x.MaYeuThich).ValueGeneratedOnAdd();
            e.HasIndex(x => new { x.MaTaiKhoan, x.MaSanPham }).IsUnique();
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<SanPham>().WithMany().HasForeignKey(x => x.MaSanPham).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DongGopSanPham>(e =>
        {
            e.ToTable("DONG_GOP_SAN_PHAM"); e.HasKey(x => x.MaDongGop); e.Property(x => x.MaDongGop).ValueGeneratedOnAdd();
            e.Property(x => x.TenSanPham).HasMaxLength(255).IsRequired(); e.Property(x => x.MaVach).HasMaxLength(50); e.Property(x => x.TrangThai).HasMaxLength(30).IsRequired();
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<LoaiSanPham>().WithMany().HasForeignKey(x => x.MaLoai).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<DanhMuc>().WithMany().HasForeignKey(x => x.MaDanhMuc).OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<HinhAnhSanPham>(e =>
        {
            e.ToTable("HINH_ANH_SAN_PHAM"); e.HasKey(x => x.MaHinhAnh); e.Property(x => x.MaHinhAnh).ValueGeneratedOnAdd(); e.Property(x => x.DuongDan).HasMaxLength(500).IsRequired();
            e.HasOne<DongGopSanPham>().WithMany().HasForeignKey(x => x.MaDongGop).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<KiemDuyet>(e =>
        {
            e.ToTable("KIEM_DUYET"); e.HasKey(x => x.MaKiemDuyet); e.Property(x => x.MaKiemDuyet).ValueGeneratedOnAdd(); e.Property(x => x.KetQua).HasMaxLength(30).IsRequired();
            e.HasOne<DongGopSanPham>().WithMany().HasForeignKey(x => x.MaDongGop).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaAdmin).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<SanPham>().WithMany().HasForeignKey(x => x.MaSanPham).OnDelete(DeleteBehavior.SetNull);
        });
        modelBuilder.Entity<DiUngThanhPhan>(e =>
        {
            e.ToTable("DI_UNG_THANH_PHAN"); e.HasKey(x => new { x.MaDiUng, x.MaThanhPhan });
            e.HasOne<DiUng>().WithMany().HasForeignKey(x => x.MaDiUng).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<ThanhPhan>().WithMany().HasForeignKey(x => x.MaThanhPhan).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<DoiTuongCanhBao>(e => { e.ToTable("DOI_TUONG_CANH_BAO"); e.HasKey(x => x.MaDoiTuong); e.Property(x => x.MaDoiTuong).ValueGeneratedOnAdd(); e.Property(x => x.MaCode).HasMaxLength(50).IsRequired(); e.Property(x => x.TenDoiTuong).HasMaxLength(100).IsRequired(); e.Property(x => x.LoaiDoiTuong).HasMaxLength(30).IsRequired(); e.HasIndex(x => x.MaCode).IsUnique(); });
        modelBuilder.Entity<QuyTacDoiTuong>(e =>
        {
            e.ToTable("QUY_TAC_DOI_TUONG"); e.HasKey(x => new { x.MaQuyTac, x.MaDoiTuong });
            e.HasOne<QuyTacCanhBao>().WithMany().HasForeignKey(x => x.MaQuyTac).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DoiTuongCanhBao>().WithMany().HasForeignKey(x => x.MaDoiTuong).OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<NguoiDungDoiTuong>(e =>
        {
            e.ToTable("NGUOI_DUNG_DOI_TUONG"); e.HasKey(x => new { x.MaTaiKhoan, x.MaDoiTuong });
            e.HasOne<TaiKhoan>().WithMany().HasForeignKey(x => x.MaTaiKhoan).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<DoiTuongCanhBao>().WithMany().HasForeignKey(x => x.MaDoiTuong).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
