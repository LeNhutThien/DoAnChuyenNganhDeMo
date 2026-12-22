namespace webTraCuuSanPhamAnToan.Models.Entities;

public sealed class VaiTro
{
    public long MaVaiTro { get; set; }
    public string TenVaiTro { get; set; } = "";
    public string? MoTa { get; set; }
    public ICollection<TaiKhoan> TaiKhoans { get; set; } = new List<TaiKhoan>();
}

public sealed class TaiKhoan
{
    public long MaTaiKhoan { get; set; }
    public long MaVaiTro { get; set; }
    public string HoTen { get; set; } = "";
    public string Email { get; set; } = "";
    public string MatKhau { get; set; } = "";
    public string? SoDienThoai { get; set; }
    public string TrangThai { get; set; } = "HOAT_DONG";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public VaiTro? VaiTro { get; set; }
}

public sealed class HoSoNguoiDung
{
    public long MaHoSo { get; set; }
    public long MaTaiKhoan { get; set; }
    public DateOnly? NgaySinh { get; set; }
    public string? GioiTinh { get; set; }
    public string? LoaiDa { get; set; }
    public string? GhiChu { get; set; }
    public TaiKhoan? TaiKhoan { get; set; }
}

public sealed class DiUng
{
    public long MaDiUng { get; set; }
    public string TenDiUng { get; set; } = "";
    public string? MoTa { get; set; }
}

public sealed class NguoiDungDiUng
{
    public long MaNguoiDungDiUng { get; set; }
    public long MaTaiKhoan { get; set; }
    public long MaDiUng { get; set; }
    public string? MucDo { get; set; }
    public string? GhiChu { get; set; }
}

public sealed class LoaiSanPham
{
    public long MaLoai { get; set; }
    public string TenLoai { get; set; } = "";
    public string? MoTa { get; set; }
}

public sealed class DanhMuc
{
    public long MaDanhMuc { get; set; }
    public long MaLoai { get; set; }
    public string TenDanhMuc { get; set; } = "";
    public string? MoTa { get; set; }
    public LoaiSanPham? LoaiSanPham { get; set; }
}

public sealed class SanPham
{
    public long MaSanPham { get; set; }
    public long MaLoai { get; set; }
    public long MaDanhMuc { get; set; }
    public string? MaVach { get; set; }
    public string TenSanPham { get; set; } = "";
    public string? ThuongHieu { get; set; }
    public string? NhaSanXuat { get; set; }
    public string? XuatXu { get; set; }
    public string? HinhAnh { get; set; }
    public string? MoTa { get; set; }
    public string? NguonDuLieu { get; set; }
    public string TrangThai { get; set; } = "DANG_HOAT_DONG";
    public DateTime NgayTao { get; set; } = DateTime.UtcNow;
    public DateTime? NgayCapNhat { get; set; }
    public string? NguyenVanThanhPhan { get; set; }
    public string TrangThaiXacMinh { get; set; } = "CHUA_XAC_MINH";
    public LoaiSanPham? LoaiSanPham { get; set; }
    public DanhMuc? DanhMuc { get; set; }
    public ICollection<SanPhamThanhPhan> ThanhPhans { get; set; } = new List<SanPhamThanhPhan>();
}

public sealed class ThanhPhan
{
    public long MaThanhPhan { get; set; }
    public string TenThanhPhan { get; set; } = "";
    public string? TenKhoaHoc { get; set; }
    public string? TenChuanHoa { get; set; }
    public string? MoTa { get; set; }
    public string? CongDung { get; set; }
    public string? NhomThanhPhan { get; set; }
    public string? LoaiSanPhamApDung { get; set; }
    public string TrangThai { get; set; } = "HOAT_DONG";
    public ICollection<TenGoiKhac> TenGoiKhacs { get; set; } = new List<TenGoiKhac>();
}

public sealed class TenGoiKhac
{
    public long MaTenGoi { get; set; }
    public long MaThanhPhan { get; set; }
    public string TenGoi { get; set; } = "";
    public string TenChuanHoa { get; set; } = "";
    public ThanhPhan? ThanhPhan { get; set; }
}

public sealed class SanPhamThanhPhan
{
    public long MaSPTP { get; set; }
    public long MaSanPham { get; set; }
    public long MaThanhPhan { get; set; }
    public int ViTri { get; set; }
    public string? HamLuong { get; set; }
    public string? GhiChu { get; set; }
    public SanPham? SanPham { get; set; }
    public ThanhPhan? ThanhPhan { get; set; }
}

public sealed class QuyTacCanhBao
{
    public long MaQuyTac { get; set; }
    public long MaThanhPhan { get; set; }
    public long? MaLoai { get; set; }
    public string MucCanhBao { get; set; } = "YELLOW";
    public string? DieuKienCanhBao { get; set; }
    public string? NguonThamKhao { get; set; }
    public string TrangThai { get; set; } = "HOAT_DONG";
}

public sealed class LichSuQuet
{
    public long MaLichSu { get; set; }
    public long? MaTaiKhoan { get; set; }
    public long? MaSanPham { get; set; }
    public string LoaiQuet { get; set; } = "";
    public string? GiaTriQuet { get; set; }
    public DateTime NgayQuet { get; set; } = DateTime.UtcNow;
    public string? TrangThai { get; set; }
}

public sealed class KetQuaPhanTich
{
    public long MaKetQua { get; set; }
    public long MaLichSu { get; set; }
    public string MucTongQuan { get; set; } = "UNKNOWN";
    public int TongSoThanhPhan { get; set; }
    public int SoThanhPhanChuaBiet { get; set; }
    public string? KetLuan { get; set; }
    public DateTime NgayPhanTich { get; set; } = DateTime.UtcNow;
    public string DoDayDu { get; set; } = "PARTIAL";
}

public sealed class ChiTietCanhBao
{
    public long MaChiTiet { get; set; }
    public long MaKetQua { get; set; }
    public long? MaThanhPhan { get; set; }
    public string TenNhanDien { get; set; } = "";
    public string MucCanhBao { get; set; } = "UNKNOWN";
    public string? LyDo { get; set; }
    public string? NguonCanhBao { get; set; }
    public string LoaiCanhBao { get; set; } = "CHUNG";
}

public sealed class SanPhamYeuThich
{
    public long MaYeuThich { get; set; }
    public long MaTaiKhoan { get; set; }
    public long MaSanPham { get; set; }
    public DateTime NgayThem { get; set; } = DateTime.UtcNow;
}

public sealed class DongGopSanPham
{
    public long MaDongGop { get; set; }
    public long MaTaiKhoan { get; set; }
    public string? MaVach { get; set; }
    public string TenSanPham { get; set; } = "";
    public long MaLoai { get; set; }
    public string? NoiDungOCR { get; set; }
    public string TrangThai { get; set; } = "CHO_DUYET";
    public DateTime NgayGui { get; set; } = DateTime.UtcNow;
    public long MaDanhMuc { get; set; }
    public string? ThuongHieu { get; set; }
    public string? NhaSanXuat { get; set; }
    public string? XuatXu { get; set; }
}

public sealed class HinhAnhSanPham
{
    public long MaHinhAnh { get; set; }
    public long MaDongGop { get; set; }
    public string DuongDan { get; set; } = "";
    public string? LoaiAnh { get; set; }
    public DateTime NgayTaiLen { get; set; } = DateTime.UtcNow;
}

public sealed class KiemDuyet
{
    public long MaKiemDuyet { get; set; }
    public long MaDongGop { get; set; }
    public long MaAdmin { get; set; }
    public string KetQua { get; set; } = "";
    public string? LyDo { get; set; }
    public DateTime NgayKiemDuyet { get; set; } = DateTime.UtcNow;
    public long? MaSanPham { get; set; }
}

public sealed class DiUngThanhPhan
{
    public long MaDiUng { get; set; }
    public long MaThanhPhan { get; set; }
}

public sealed class DoiTuongCanhBao
{
    public long MaDoiTuong { get; set; }
    public string MaCode { get; set; } = "";
    public string TenDoiTuong { get; set; } = "";
    public string LoaiDoiTuong { get; set; } = "OTHER";
    public string? MoTa { get; set; }
}

public sealed class QuyTacDoiTuong
{
    public long MaQuyTac { get; set; }
    public long MaDoiTuong { get; set; }
}

public sealed class NguoiDungDoiTuong
{
    public long MaTaiKhoan { get; set; }
    public long MaDoiTuong { get; set; }
}
