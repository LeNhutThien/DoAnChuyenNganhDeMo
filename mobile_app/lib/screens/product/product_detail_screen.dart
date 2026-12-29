import 'package:flutter/material.dart';
import '../../models/analysis_models.dart';
import '../../models/product_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import '../result_screen.dart';

class ProductDetailScreen extends StatefulWidget {
  final int productId;

  const ProductDetailScreen({super.key, required this.productId});

  @override
  State<ProductDetailScreen> createState() => _ProductDetailScreenState();
}

class _ProductDetailScreenState extends State<ProductDetailScreen> {
  final _api = ApiService();
  bool _loading = true;
  bool _togglingFav = false;
  bool _analyzing = false;
  String? _error;
  ProductDetail? _detail;
  bool _isFavorite = false;

  @override
  void initState() {
    super.initState();
    _loadDetail();
  }

  Future<void> _loadDetail() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final detail = await _api.getProductDetail(widget.productId);
      if (!mounted) return;
      setState(() {
        _detail = detail;
        _isFavorite = detail.isFavorite;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _toggleFavorite() async {
    if (_togglingFav) return;
    final loggedIn = await _api.isLoggedIn();
    if (!loggedIn) {
      if (!mounted) return;
      final goLogin = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Text('Yêu cầu đăng nhập'),
          content: const Text('Bạn đang ở chế độ Khách. Hãy đăng nhập để lưu sản phẩm yêu thích.'),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Để sau')),
            ElevatedButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Đăng nhập')),
          ],
        ),
      );
      if (goLogin == true && mounted) {
        final ok = await Navigator.push<bool>(
          context,
          MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
        );
        if (ok == true) _loadDetail();
      }
      return;
    }

    setState(() => _togglingFav = true);
    try {
      if (_isFavorite) {
        await _api.removeFavorite(widget.productId);
      } else {
        await _api.addFavorite(widget.productId);
      }
      if (!mounted) return;
      setState(() => _isFavorite = !_isFavorite);
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: Text(_isFavorite ? 'Đã thêm vào yêu thích.' : 'Đã bỏ khỏi yêu thích.'),
        ),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted) setState(() => _togglingFav = false);
    }
  }

  Future<void> _analyzeWithProfile() async {
    final detail = _detail;
    if (detail == null || _analyzing) return;

    if (detail.analysis != null) {
      await Navigator.push(
        context,
        MaterialPageRoute(builder: (_) => ResultScreen(result: detail.analysis!)),
      );
      return;
    }

    setState(() => _analyzing = true);
    try {
      AnalysisResult result;
      if (detail.barcode != null && detail.barcode!.isNotEmpty) {
        result = await _api.analyzeBarcode(detail.barcode!, productTypeId: detail.productTypeId);
      } else {
        final text = (detail.rawIngredients?.isNotEmpty == true)
            ? detail.rawIngredients!
            : detail.ingredients.map((e) => e.name).join(', ');
        result = await _api.analyzeText(text, productTypeId: detail.productTypeId);
      }
      if (!mounted) return;
      await Navigator.push(
        context,
        MaterialPageRoute(builder: (_) => ResultScreen(result: result)),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    } finally {
      if (mounted) setState(() => _analyzing = false);
    }
  }

  Color _levelColor(String level) {
    switch (level.toUpperCase()) {
      case 'GREEN':
        return Colors.green.shade700;
      case 'YELLOW':
        return Colors.orange.shade700;
      case 'RED':
        return Colors.red.shade700;
      default:
        return Colors.grey.shade700;
    }
  }

  String _typeLabel(String code) {
    if (code == 'THUC_PHAM') return 'Thực phẩm';
    if (code == 'MY_PHAM') return 'Mỹ phẩm';
    return code;
  }

  @override
  Widget build(BuildContext context) {
    final alts = _detail?.analysis?.alternatives ?? const [];

    return Scaffold(
      appBar: AppBar(
        title: Text(_detail?.name ?? 'Chi tiết sản phẩm'),
        actions: [
          if (_detail != null)
            IconButton(
              icon: Icon(
                _isFavorite ? Icons.favorite : Icons.favorite_border,
                color: _isFavorite ? Colors.pink : null,
              ),
              tooltip: _isFavorite ? 'Bỏ yêu thích' : 'Thêm vào yêu thích',
              onPressed: _toggleFavorite,
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!, style: const TextStyle(color: Colors.red)))
              : _detail == null
                  ? const Center(child: Text('Không tìm thấy sản phẩm.'))
                  : ListView(
                      padding: const EdgeInsets.all(16),
                      children: [
                        if (_detail!.imageUrl != null && _detail!.imageUrl!.startsWith('http'))
                          Padding(
                            padding: const EdgeInsets.only(bottom: 12),
                            child: ClipRRect(
                              borderRadius: BorderRadius.circular(10),
                              child: Image.network(
                                _detail!.imageUrl!,
                                height: 180,
                                fit: BoxFit.contain,
                                errorBuilder: (_, _, _) => const SizedBox.shrink(),
                              ),
                            ),
                          ),
                        Text(
                          _detail!.name,
                          style: const TextStyle(fontSize: 20, fontWeight: FontWeight.bold),
                        ),
                        const SizedBox(height: 8),
                        Card(
                          child: Padding(
                            padding: const EdgeInsets.all(12),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text('Loại sản phẩm: ${_typeLabel(_detail!.productTypeCode)} • ${_detail!.categoryName}'),
                                if (_detail!.brand != null && _detail!.brand!.isNotEmpty)
                                  Text('Thương hiệu: ${_detail!.brand}'),
                                if (_detail!.manufacturer != null && _detail!.manufacturer!.isNotEmpty)
                                  Text('Nhà sản xuất: ${_detail!.manufacturer}'),
                                if (_detail!.origin != null && _detail!.origin!.isNotEmpty)
                                  Text('Xuất xứ: ${_detail!.origin}'),
                                if (_detail!.barcode != null && _detail!.barcode!.isNotEmpty)
                                  Text('Mã vạch: ${_detail!.barcode}'),
                                Text('Nguồn dữ liệu: ${_detail!.dataSource ?? 'INTERNAL_DB'}'),
                                Text(
                                  'Trạng thái xác minh: ${_detail!.verificationStatus == 'DA_XAC_MINH' ? 'Đã xác minh' : 'Chưa xác minh'}',
                                  style: TextStyle(
                                    color: _detail!.verificationStatus == 'DA_XAC_MINH'
                                        ? Colors.teal
                                        : Colors.orange.shade800,
                                    fontWeight: FontWeight.w500,
                                  ),
                                ),
                              ],
                            ),
                          ),
                        ),
                        const SizedBox(height: 12),
                        ElevatedButton.icon(
                          onPressed: _analyzing ? null : _analyzeWithProfile,
                          style: ElevatedButton.styleFrom(
                            padding: const EdgeInsets.symmetric(vertical: 12),
                          ),
                          icon: const Icon(Icons.analytics_outlined),
                          label: Text(
                            _detail!.analysis != null
                                ? 'Phân tích theo hồ sơ của tôi (${_detail!.analysis!.warningLevel})'
                                : 'Phân tích theo hồ sơ của tôi',
                          ),
                        ),
                        const SizedBox(height: 18),
                        const Text(
                          'Bảng thành phần',
                          style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                        ),
                        const SizedBox(height: 8),
                        if (_detail!.rawIngredients != null && _detail!.rawIngredients!.isNotEmpty)
                          Container(
                            padding: const EdgeInsets.all(12),
                            decoration: BoxDecoration(
                              color: Colors.grey.shade100,
                              borderRadius: BorderRadius.circular(8),
                            ),
                            child: Text(_detail!.rawIngredients!),
                          ),
                        if (_detail!.ingredients.isNotEmpty) ...[
                          const SizedBox(height: 8),
                          ..._detail!.ingredients.map((i) => ListTile(
                                dense: true,
                                leading: Text('#${i.position}'),
                                title: Text(i.name),
                                subtitle: i.scientificName != null ? Text(i.scientificName!) : null,
                                trailing: i.concentration != null ? Text(i.concentration!) : null,
                              )),
                        ] else if (_detail!.rawIngredients == null || _detail!.rawIngredients!.isEmpty)
                          const Text('Chưa có dữ liệu thành phần.'),
                        if (alts.isNotEmpty) ...[
                          const SizedBox(height: 18),
                          const Text(
                            'Sản phẩm thay thế an toàn hơn',
                            style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                          ),
                          const SizedBox(height: 8),
                          ...alts.map((alt) => Card(
                                child: ListTile(
                                  title: Text(alt.name),
                                  subtitle: Text('${alt.brand ?? ''} ${alt.summary}'.trim()),
                                  trailing: Chip(
                                    label: Text(
                                      alt.warningLevel,
                                      style: const TextStyle(color: Colors.white, fontSize: 12),
                                    ),
                                    backgroundColor: _levelColor(alt.warningLevel),
                                  ),
                                  onTap: alt.id > 0
                                      ? () => Navigator.push(
                                            context,
                                            MaterialPageRoute(
                                              builder: (_) => ProductDetailScreen(productId: alt.id),
                                            ),
                                          )
                                      : null,
                                ),
                              )),
                        ],
                      ],
                    ),
    );
  }
}
