import 'package:flutter/material.dart';
import '../../models/history_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import 'history_detail_screen.dart';

class HistoryScreen extends StatefulWidget {
  const HistoryScreen({super.key});

  @override
  State<HistoryScreen> createState() => _HistoryScreenState();
}

class _HistoryScreenState extends State<HistoryScreen> {
  final _api = ApiService();
  bool _loading = true;
  bool _isGuest = false;
  String? _error;
  List<ScanHistorySummary> _items = [];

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

    final loggedIn = await _api.isLoggedIn();
    if (!loggedIn) {
      if (!mounted) return;
      setState(() {
        _isGuest = true;
        _items = [];
        _loading = false;
      });
      return;
    }

    try {
      final items = await _api.getHistory();
      if (!mounted) return;
      setState(() {
        _isGuest = false;
        _items = items;
      });
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      setState(() => _isGuest = true);
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _deleteItem(ScanHistorySummary item) async {
    try {
      await _api.deleteHistoryItem(item.historyId);
      if (!mounted) return;
      setState(() => _items.removeWhere((x) => x.historyId == item.historyId));
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Đã xóa mục lịch sử.')),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _confirmClearAll() async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Xóa toàn bộ lịch sử?'),
        content: const Text('Bạn có chắc muốn xóa tất cả lịch sử quét cá nhân?'),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Hủy')),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: Colors.red, foregroundColor: Colors.white),
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Xóa tất cả'),
          ),
        ],
      ),
    );
    if (ok != true) return;

    try {
      await _api.clearHistory();
      if (!mounted) return;
      setState(() => _items.clear());
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Đã xóa toàn bộ lịch sử quét.')),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      await _loadData();
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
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

  String _formatDate(DateTime dt) {
    final local = dt.toLocal();
    final d = local.day.toString().padLeft(2, '0');
    final m = local.month.toString().padLeft(2, '0');
    final h = local.hour.toString().padLeft(2, '0');
    final min = local.minute.toString().padLeft(2, '0');
    return '$d/$m/${local.year} $h:$min';
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Lịch sử quét'),
        actions: [
          if (!_isGuest && _items.isNotEmpty)
            IconButton(
              tooltip: 'Xóa toàn bộ lịch sử',
              icon: const Icon(Icons.delete_sweep_outlined),
              onPressed: _confirmClearAll,
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _isGuest
              ? Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Icon(Icons.history, size: 64, color: Colors.teal),
                        const SizedBox(height: 12),
                        const Text(
                          'Đăng nhập để xem lịch sử quét cá nhân',
                          textAlign: TextAlign.center,
                          style: TextStyle(fontSize: 16, fontWeight: FontWeight.w600),
                        ),
                        const SizedBox(height: 14),
                        ElevatedButton(
                          onPressed: () async {
                            final ok = await Navigator.push<bool>(
                              context,
                              MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
                            );
                            if (ok == true) _loadData();
                          },
                          child: const Text('Đăng nhập'),
                        ),
                      ],
                    ),
                  ),
                )
              : _error != null
                  ? Center(child: Text(_error!, style: const TextStyle(color: Colors.red)))
                  : RefreshIndicator(
                      onRefresh: _loadData,
                      child: _items.isEmpty
                          ? ListView(
                              children: const [
                                SizedBox(height: 80),
                                Center(child: Text('Chưa có lịch sử quét nào.')),
                              ],
                            )
                          : ListView.builder(
                              padding: const EdgeInsets.all(12),
                              itemCount: _items.length,
                              itemBuilder: (_, index) {
                                final item = _items[index];
                                final title = item.productName?.isNotEmpty == true
                                    ? item.productName!
                                    : (item.scanValue?.isNotEmpty == true
                                        ? item.scanValue!
                                        : 'Phân tích #${item.historyId}');
                                final color = _levelColor(item.warningLevel);

                                return Card(
                                  child: ListTile(
                                    leading: CircleAvatar(
                                      backgroundColor: color.withValues(alpha: 0.14),
                                      child: Icon(
                                        item.scanType == 'BARCODE'
                                            ? Icons.qr_code_2
                                            : Icons.document_scanner_outlined,
                                        color: color,
                                      ),
                                    ),
                                    title: Text(
                                      title,
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                      style: const TextStyle(fontWeight: FontWeight.w600),
                                    ),
                                    subtitle: Column(
                                      crossAxisAlignment: CrossAxisAlignment.start,
                                      children: [
                                        Text('${item.scanType} • ${_formatDate(item.scannedAt)}'),
                                        const SizedBox(height: 4),
                                        Wrap(
                                          spacing: 6,
                                          children: [
                                            Container(
                                              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                              decoration: BoxDecoration(
                                                color: color,
                                                borderRadius: BorderRadius.circular(12),
                                              ),
                                              child: Text(
                                                item.warningLevel,
                                                style: const TextStyle(color: Colors.white, fontSize: 11),
                                              ),
                                            ),
                                            Container(
                                              padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                                              decoration: BoxDecoration(
                                                color: Colors.blueGrey.shade100,
                                                borderRadius: BorderRadius.circular(12),
                                              ),
                                              child: Text(
                                                item.dataCompleteness,
                                                style: const TextStyle(fontSize: 11),
                                              ),
                                            ),
                                          ],
                                        ),
                                      ],
                                    ),
                                    trailing: IconButton(
                                      icon: const Icon(Icons.delete_outline, color: Colors.red),
                                      onPressed: () => _deleteItem(item),
                                    ),
                                    onTap: () => Navigator.push(
                                      context,
                                      MaterialPageRoute(
                                        builder: (_) => HistoryDetailScreen(historyId: item.historyId),
                                      ),
                                    ),
                                  ),
                                );
                              },
                            ),
                    ),
    );
  }
}
