import 'package:flutter/material.dart';
import '../../models/user_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';

class AllergyScreen extends StatefulWidget {
  const AllergyScreen({super.key});

  @override
  State<AllergyScreen> createState() => _AllergyScreenState();
}

class _AllergyScreenState extends State<AllergyScreen> {
  final _api = ApiService();
  bool _loading = true;
  String? _error;

  List<UserAllergy> _userAllergies = [];
  List<AllergyCatalogItem> _catalog = [];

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
      final results = await Future.wait([
        _api.getUserAllergies(),
        _api.getAllergyCatalog(),
      ]);
      if (!mounted) return;
      setState(() {
        _userAllergies = results[0] as List<UserAllergy>;
        _catalog = results[1] as List<AllergyCatalogItem>;
      });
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

  Future<void> _openAddDialog() async {
    if (_catalog.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Danh mục dị ứng từ máy chủ hiện đang trống.')),
      );
      return;
    }

    int selectedAllergyId = _catalog.first.allergyId;
    String severity = 'TRUNG_BINH';
    final noteController = TextEditingController();

    final added = await showDialog<bool>(
      context: context,
      builder: (ctx) => StatefulBuilder(
        builder: (ctx, setDialogState) => AlertDialog(
          title: const Text('Thêm dị ứng cá nhân'),
          content: SingleChildScrollView(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                DropdownButtonFormField<int>(
                  initialValue: selectedAllergyId,
                  isExpanded: true,
                  decoration: const InputDecoration(
                    labelText: 'Nhóm dị ứng',
                    border: OutlineInputBorder(),
                  ),
                  items: _catalog
                      .map((a) => DropdownMenuItem(
                            value: a.allergyId,
                            child: Text(a.name),
                          ))
                      .toList(),
                  onChanged: (v) {
                    if (v != null) setDialogState(() => selectedAllergyId = v);
                  },
                ),
                const SizedBox(height: 12),
                DropdownButtonFormField<String>(
                  initialValue: severity,
                  decoration: const InputDecoration(
                    labelText: 'Mức độ',
                    border: OutlineInputBorder(),
                  ),
                  items: const [
                    DropdownMenuItem(value: 'THAP', child: Text('Thấp')),
                    DropdownMenuItem(value: 'TRUNG_BINH', child: Text('Trung bình')),
                    DropdownMenuItem(value: 'CAO', child: Text('Cao (Nghiêm trọng)')),
                  ],
                  onChanged: (v) {
                    if (v != null) setDialogState(() => severity = v);
                  },
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: noteController,
                  decoration: const InputDecoration(
                    labelText: 'Ghi chú (tùy chọn)',
                    border: OutlineInputBorder(),
                  ),
                ),
              ],
            ),
          ),
          actions: [
            TextButton(
              onPressed: () => Navigator.pop(ctx, false),
              child: const Text('Hủy'),
            ),
            ElevatedButton(
              onPressed: () => Navigator.pop(ctx, true),
              child: const Text('Lưu'),
            ),
          ],
        ),
      ),
    );

    final note = noteController.text;
    noteController.dispose();

    if (added != true) return;

    try {
      await _api.addAllergy(
        allergyId: selectedAllergyId,
        severity: severity,
        note: note,
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Đã cập nhật danh sách dị ứng.')),
      );
      await _loadData();
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  Future<void> _deleteAllergy(UserAllergy item) async {
    try {
      await _api.deleteAllergy(item.id);
      if (!mounted) return;
      setState(() => _userAllergies.removeWhere((x) => x.id == item.id));
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Đã xóa dị ứng "${item.allergyName}".')),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Quản lý dị ứng cá nhân')),
      floatingActionButton: FloatingActionButton.extended(
        onPressed: _openAddDialog,
        icon: const Icon(Icons.add),
        label: const Text('Thêm dị ứng'),
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!, style: const TextStyle(color: Colors.red)))
              : RefreshIndicator(
                  onRefresh: _loadData,
                  child: _userAllergies.isEmpty
                      ? ListView(
                          children: const [
                            SizedBox(height: 80),
                            Center(child: Text('Bạn chưa khai báo dị ứng nào.')),
                          ],
                        )
                      : ListView.builder(
                          padding: const EdgeInsets.all(12),
                          itemCount: _userAllergies.length,
                          itemBuilder: (_, index) {
                            final item = _userAllergies[index];
                            return Card(
                              child: ListTile(
                                leading: const Icon(Icons.warning_amber, color: Colors.orange),
                                title: Text(item.allergyName,
                                    style: const TextStyle(fontWeight: FontWeight.w600)),
                                subtitle: Text(
                                  [
                                    if (item.severity != null) 'Mức độ: ${item.severity}',
                                    if (item.note != null && item.note!.isNotEmpty) item.note!,
                                  ].join(' • '),
                                ),
                                trailing: IconButton(
                                  icon: const Icon(Icons.delete_outline, color: Colors.red),
                                  onPressed: () => _deleteAllergy(item),
                                ),
                              ),
                            );
                          },
                        ),
                ),
    );
  }
}
