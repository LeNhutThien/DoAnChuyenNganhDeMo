import 'package:flutter/material.dart';
import '../models/analysis_models.dart';
import '../services/api_client.dart';
import '../services/api_service.dart';
import 'auth/login_screen.dart';
import 'contribution/contribution_form_screen.dart';
import 'product/product_detail_screen.dart';

typedef AnalysisResultScreen = ResultScreen;

class ResultScreen extends StatefulWidget {
  final AnalysisResult result;
  final String? scannedBarcode;
  final String? rawOcrText;

  const ResultScreen({
    super.key,
    required this.result,
    this.scannedBarcode,
    this.rawOcrText,
  });

  @override
  State<ResultScreen> createState() => _ResultScreenState();
}

class _ResultScreenState extends State<ResultScreen> {
  final _api = ApiService();
  late List<AlternativeProduct> _alternatives;
  bool _loadingAlts = false;
  bool _isFavorite = false;
  bool _togglingFav = false;

  @override
  void initState() {
    super.initState();
    _alternatives = widget.result.alternatives;
    if (_alternatives.isEmpty && widget.result.productId != null) {
      _loadAlternatives(widget.result.productId!);
    }
    if (widget.result.productId != null) {
      _checkFavorite(widget.result.productId!);
    }
  }

  Future<void> _loadAlternatives(int productId) async {
    setState(() => _loadingAlts = true);
    final items = await _api.getAlternatives(productId);
    if (!mounted) return;
    setState(() {
      _alternatives = items;
      _loadingAlts = false;
    });
  }

  Future<void> _checkFavorite(int productId) async {
    if (!await _api.isLoggedIn()) return;
    try {
      final detail = await _api.getProductDetail(productId);
      if (!mounted) return;
      setState(() => _isFavorite = detail.isFavorite);
    } catch (_) {}
  }

  Future<void> _toggleFavorite() async {
    final productId = widget.result.productId;
    if (productId == null || _togglingFav) return;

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
        if (ok == true) _checkFavorite(productId);
      }
      return;
    }

    setState(() => _togglingFav = true);
    try {
      if (_isFavorite) {
        await _api.removeFavorite(productId);
      } else {
        await _api.addFavorite(productId);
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

  String _levelLabel(String level) {
    switch (level.toUpperCase()) {
      case 'GREEN':
        return 'AN TOÀN (GREEN)';
      case 'YELLOW':
        return 'THẬN TRỌNG (YELLOW)';
      case 'RED':
        return 'CẢNH BÁO CAO (RED)';
      default:
        return 'CHƯA ĐỦ DỮ LIỆU (UNKNOWN)';
    }
  }

  @override
  Widget build(BuildContext context) {
    final res = widget.result;
    final bannerColor = _levelColor(res.warningLevel);

    return Scaffold(
      appBar: AppBar(
        title: Text(res.productName ?? 'Kết quả phân tích'),
        actions: [
          if (res.productId != null)
            IconButton(
              icon: Icon(
                _isFavorite ? Icons.favorite : Icons.favorite_border,
                color: _isFavorite ? Colors.pink : null,
              ),
              tooltip: _isFavorite ? 'Bỏ yêu thích' : 'Lưu yêu thích',
              onPressed: _toggleFavorite,
            ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Container(
            padding: const EdgeInsets.all(16),
            decoration: BoxDecoration(
              color: bannerColor.withValues(alpha: 0.12),
              border: Border.all(color: bannerColor, width: 1.5),
              borderRadius: BorderRadius.circular(10),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(
                  _levelLabel(res.warningLevel),
                  style: TextStyle(
                    fontSize: 18,
                    fontWeight: FontWeight.bold,
                    color: bannerColor,
                  ),
                ),
                const SizedBox(height: 4),
                Text(
                  'Độ đầy đủ dữ liệu: ${res.dataCompleteness} • ${res.isPersonalized ? 'Đã cá nhân hóa' : 'Chế độ Khách'}',
                  style: const TextStyle(fontSize: 12, color: Colors.black54),
                ),
                if (res.dataSource.sourceName.isNotEmpty)
                  Text(
                    'Nguồn: ${res.dataSource.sourceName} (${res.dataSource.verificationStatus})',
                    style: const TextStyle(fontSize: 12, color: Colors.black54),
                  ),
                if (res.recommendation.isNotEmpty) ...[
                  const SizedBox(height: 6),
                  Text(res.recommendation),
                ],
              ],
            ),
          ),
          if (res.warningGroups.cheo.isNotEmpty) ...[
            const SizedBox(height: 14),
            Container(
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: Colors.amber.shade50,
                border: Border.all(color: Colors.amber.shade700),
                borderRadius: BorderRadius.circular(8),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const Text(
                    'Cảnh báo nhiễm chéo ("Có thể chứa...")',
                    style: TextStyle(fontWeight: FontWeight.bold),
                  ),
                  const SizedBox(height: 4),
                  for (final cw in res.warningGroups.cheo) Text('• $cw'),
                ],
              ),
            ),
          ],
          const SizedBox(height: 18),
          const Text(
            'Chi tiết thành phần',
            style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
          ),
          const SizedBox(height: 8),
          if (res.ingredients.isEmpty)
            const Text('Không có thành phần nào được bóc tách.'),
          ...res.ingredients.map((item) {
            final color = _levelColor(item.warningLevel);
            return Card(
              child: ListTile(
                title: Text(item.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                subtitle: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      'Khớp: ${item.matchType}',
                      style: const TextStyle(fontSize: 12, color: Colors.black54),
                    ),
                    for (final r in item.personalReasons)
                      Text('• Cá nhân: $r', style: const TextStyle(color: Colors.red)),
                    for (final r in item.generalReasons) Text('• Chung: $r'),
                  ],
                ),
                trailing: Chip(
                  label: Text(
                    item.warningLevel,
                    style: const TextStyle(color: Colors.white, fontSize: 12),
                  ),
                  backgroundColor: color,
                ),
              ),
            );
          }),
          const SizedBox(height: 18),
          const Text(
            'Sản phẩm thay thế an toàn hơn',
            style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
          ),
          const SizedBox(height: 8),
          if (_loadingAlts) const Center(child: CircularProgressIndicator()),
          if (!_loadingAlts && _alternatives.isEmpty)
            const Text('Chưa có gợi ý sản phẩm thay thế.'),
          ..._alternatives.map((alt) {
            return Card(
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
            );
          }),
          if (res.productId == null) ...[
            const SizedBox(height: 18),
            OutlinedButton.icon(
              onPressed: () {
                Navigator.push(
                  context,
                  MaterialPageRoute(
                    builder: (_) => ContributionFormScreen(
                      initialBarcode: widget.scannedBarcode,
                      initialOcrText: widget.rawOcrText,
                      initialProductTypeCode: res.productTypeCode.isNotEmpty
                          ? res.productTypeCode
                          : null,
                    ),
                  ),
                );
              },
              icon: const Icon(Icons.add_box_outlined),
              label: const Text('Đóng góp sản phẩm này vào hệ thống'),
            ),
          ],
        ],
      ),
    );
  }
}
