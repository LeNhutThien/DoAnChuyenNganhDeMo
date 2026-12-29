import 'package:flutter/material.dart';
import '../../models/history_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import '../product/product_detail_screen.dart';

class HistoryDetailScreen extends StatefulWidget {
  final int historyId;

  const HistoryDetailScreen({super.key, required this.historyId});

  @override
  State<HistoryDetailScreen> createState() => _HistoryDetailScreenState();
}

class _HistoryDetailScreenState extends State<HistoryDetailScreen> {
  final _api = ApiService();
  bool _loading = true;
  String? _error;
  ScanHistoryDetail? _detail;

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
      final detail = await _api.getHistoryDetail(widget.historyId);
      if (!mounted) return;
      setState(() => _detail = detail);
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

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Chi tiết lịch sử quét')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!, style: const TextStyle(color: Colors.red)))
              : _detail == null
                  ? const Center(child: Text('Không có dữ liệu.'))
                  : ListView(
                      padding: const EdgeInsets.all(16),
                      children: [
                        Container(
                          padding: const EdgeInsets.all(14),
                          decoration: BoxDecoration(
                            color: _levelColor(_detail!.warningLevel).withValues(alpha: 0.12),
                            border: Border.all(color: _levelColor(_detail!.warningLevel)),
                            borderRadius: BorderRadius.circular(10),
                          ),
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(
                                'Mức cảnh báo: ${_detail!.warningLevel} (${_detail!.dataCompleteness})',
                                style: TextStyle(
                                  fontWeight: FontWeight.bold,
                                  fontSize: 16,
                                  color: _levelColor(_detail!.warningLevel),
                                ),
                              ),
                              const SizedBox(height: 6),
                              Text('Loại quét: ${_detail!.scanType}'),
                              if (_detail!.scanValue != null)
                                Text('Giá trị: ${_detail!.scanValue}', maxLines: 3, overflow: TextOverflow.ellipsis),
                              Text('Tổng thành phần: ${_detail!.totalIngredients} • Chưa nhận diện: ${_detail!.unknownIngredients}'),
                              if (_detail!.conclusion != null) ...[
                                const SizedBox(height: 6),
                                Text(_detail!.conclusion!),
                              ],
                            ],
                          ),
                        ),
                        if (_detail!.product != null) ...[
                          const SizedBox(height: 12),
                          Card(
                            child: ListTile(
                              title: Text(_detail!.product!.name,
                                  style: const TextStyle(fontWeight: FontWeight.bold)),
                              subtitle: Text(_detail!.product!.brand ?? _detail!.product!.categoryName),
                              trailing: const Icon(Icons.chevron_right),
                              onTap: () => Navigator.push(
                                context,
                                MaterialPageRoute(
                                  builder: (_) => ProductDetailScreen(productId: _detail!.product!.id),
                                ),
                              ),
                            ),
                          ),
                        ],
                        const SizedBox(height: 16),
                        const Text(
                          'Chi tiết cảnh báo đã ghi nhận',
                          style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                        ),
                        const SizedBox(height: 8),
                        if (_detail!.warnings.isEmpty)
                          const Text('Không có cảnh báo chi tiết nào được ghi nhận.'),
                        ..._detail!.warnings.map((w) {
                          return Card(
                            child: ListTile(
                              title: Text(w.detectedName,
                                  style: const TextStyle(fontWeight: FontWeight.w600)),
                              subtitle: Text('[${w.warningGroup}] ${w.reason ?? ''}'),
                              trailing: Chip(
                                label: Text(
                                  w.warningLevel,
                                  style: const TextStyle(color: Colors.white, fontSize: 12),
                                ),
                                backgroundColor: _levelColor(w.warningLevel),
                              ),
                            ),
                          );
                        }),
                      ],
                    ),
    );
  }
}
