import 'package:flutter/material.dart';
import '../../models/contribution_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import '../product/product_detail_screen.dart';
import 'contribution_form_screen.dart';

class MyContributionsScreen extends StatefulWidget {
  const MyContributionsScreen({super.key});

  @override
  State<MyContributionsScreen> createState() => _MyContributionsScreenState();
}

class _MyContributionsScreenState extends State<MyContributionsScreen> {
  final _api = ApiService();
  bool _loading = true;
  String? _error;
  List<ContributionItem> _items = [];

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  Future<void> _loadData() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final items = await _api.getMyContributions();
      if (!mounted) return;
      setState(() => _items = items);
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Color _statusColor(String status) {
    switch (status.toUpperCase()) {
      case 'DA_DUYET':
        return Colors.green.shade700;
      case 'TU_CHOI':
        return Colors.red.shade700;
      default:
        return Colors.orange.shade700;
    }
  }

  String _statusLabel(String status) {
    switch (status.toUpperCase()) {
      case 'DA_DUYET':
        return 'Đã duyệt';
      case 'TU_CHOI':
        return 'Từ chối';
      default:
        return 'Chờ duyệt';
    }
  }

  String _formatDate(DateTime dt) {
    final local = dt.toLocal();
    final d = local.day.toString().padLeft(2, '0');
    final m = local.month.toString().padLeft(2, '0');
    return '$d/$m/${local.year}';
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Đóng góp của tôi')),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: () async {
          await Navigator.push(
            context,
            MaterialPageRoute(builder: (_) => const ContributionFormScreen()),
          );
          _loadData();
        },
        icon: const Icon(Icons.add),
        label: const Text('Đóng góp mới'),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!, style: const TextStyle(color: Colors.red)))
              : RefreshIndicator(
                  onRefresh: _loadData,
                  child: _items.isEmpty
                      ? ListView(
                          children: const [
                            SizedBox(height: 80),
                            Center(child: Text('Bạn chưa gửi đóng góp sản phẩm nào.')),
                          ],
                        )
                      : ListView.builder(
                          padding: const EdgeInsets.all(12),
                          itemCount: _items.length,
                          itemBuilder: (_, index) {
                            final item = _items[index];
                            final color = _statusColor(item.status);
                            return Card(
                              child: Padding(
                                padding: const EdgeInsets.all(12),
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Row(
                                      children: [
                                        Expanded(
                                          child: Text(
                                            item.productName,
                                            style: const TextStyle(
                                              fontSize: 16,
                                              fontWeight: FontWeight.bold,
                                            ),
                                          ),
                                        ),
                                        Chip(
                                          label: Text(
                                            _statusLabel(item.status),
                                            style: const TextStyle(color: Colors.white, fontSize: 12),
                                          ),
                                          backgroundColor: color,
                                        ),
                                      ],
                                    ),
                                    Text(
                                      '${item.categoryName} • Ảnh: ${item.imageCount} • Gửi ngày ${_formatDate(item.submittedAt)}',
                                      style: const TextStyle(color: Colors.black54, fontSize: 13),
                                    ),
                                    if (item.barcode != null && item.barcode!.isNotEmpty)
                                      Text('Mã vạch: ${item.barcode}', style: const TextStyle(fontSize: 13)),
                                    if (item.rejectionReason != null && item.rejectionReason!.isNotEmpty) ...[
                                      const SizedBox(height: 6),
                                      Text(
                                        'Lý do từ chối: ${item.rejectionReason}',
                                        style: const TextStyle(color: Colors.red),
                                      ),
                                    ],
                                    if (item.approvedProductId != null) ...[
                                      const SizedBox(height: 6),
                                      Align(
                                        alignment: Alignment.centerRight,
                                        child: TextButton(
                                          onPressed: () => Navigator.push(
                                            context,
                                            MaterialPageRoute(
                                              builder: (_) => ProductDetailScreen(
                                                productId: item.approvedProductId!,
                                              ),
                                            ),
                                          ),
                                          child: const Text('Xem sản phẩm đã duyệt'),
                                        ),
                                      ),
                                    ],
                                  ],
                                ),
                              ),
                            );
                          },
                        ),
                ),
    );
  }
}
