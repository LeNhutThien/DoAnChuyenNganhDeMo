import 'package:flutter/material.dart';
import '../../models/user_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';

class HealthProfileScreen extends StatefulWidget {
  const HealthProfileScreen({super.key});

  @override
  State<HealthProfileScreen> createState() => _HealthProfileScreenState();
}

class _HealthProfileScreenState extends State<HealthProfileScreen> {
  final _api = ApiService();
  final _dobController = TextEditingController();
  final _noteController = TextEditingController();

  bool _loading = true;
  bool _saving = false;
  String? _error;

  String? _gender;
  String? _skinType;
  List<WatchGroup> _watchGroups = [];

  static const List<String> _genderOptions = ['Nam', 'Nữ', 'Khác'];
  static const List<String> _skinTypeOptions = [
    'Da thường',
    'Da dầu',
    'Da khô',
    'Da hỗn hợp',
    'Da nhạy cảm',
  ];

  @override
  void initState() {
    super.initState();
    _loadData();
  }

  @override
  void dispose() {
    _dobController.dispose();
    _noteController.dispose();
    super.dispose();
  }

  Future<void> _loadData() async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final profile = await _api.getHealthProfile();
      final groups = await _api.getWatchGroups();
      if (!mounted) return;
      setState(() {
        _dobController.text = profile.ngaySinh ?? '';
        _gender = _genderOptions.contains(profile.gioiTinh) ? profile.gioiTinh : null;
        _skinType = _skinTypeOptions.contains(profile.loaiDa) ? profile.loaiDa : null;
        _noteController.text = profile.ghiChu ?? '';
        _watchGroups = groups;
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

  Future<void> _pickDate() async {
    final initial = DateTime.tryParse(_dobController.text) ?? DateTime(2000, 1, 1);
    final picked = await showDatePicker(
      context: context,
      initialDate: initial,
      firstDate: DateTime(1920),
      lastDate: DateTime.now(),
    );
    if (picked != null) {
      final y = picked.year.toString().padLeft(4, '0');
      final m = picked.month.toString().padLeft(2, '0');
      final d = picked.day.toString().padLeft(2, '0');
      setState(() => _dobController.text = '$y-$m-$d');
    }
  }

  Future<void> _save() async {
    setState(() {
      _saving = true;
      _error = null;
    });

    try {
      final dob = _dobController.text.trim();
      await _api.updateHealthProfile(
        ngaySinh: dob.isEmpty ? null : dob,
        gioiTinh: _gender,
        loaiDa: _skinType,
        ghiChu: _noteController.text.trim().isEmpty ? null : _noteController.text.trim(),
      );

      final selectedCodes = _watchGroups
          .where((g) => g.isSelected)
          .map((g) => g.code)
          .toList();
      final updatedGroups = await _api.updateWatchGroups(selectedCodes);

      if (!mounted) return;
      setState(() => _watchGroups = updatedGroups);
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Đã lưu hồ sơ sức khỏe và nhóm cần chú ý.')),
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
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Hồ sơ sức khỏe & Nhóm chú ý')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : ListView(
              padding: const EdgeInsets.all(16),
              children: [
                TextField(
                  controller: _dobController,
                  readOnly: true,
                  onTap: _pickDate,
                  decoration: InputDecoration(
                    labelText: 'Ngày sinh (YYYY-MM-DD)',
                    border: const OutlineInputBorder(),
                    suffixIcon: IconButton(
                      icon: const Icon(Icons.calendar_today),
                      onPressed: _pickDate,
                    ),
                  ),
                ),
                const SizedBox(height: 12),
                DropdownButtonFormField<String>(
                  initialValue: _gender,
                  decoration: const InputDecoration(
                    labelText: 'Giới tính',
                    border: OutlineInputBorder(),
                  ),
                  items: _genderOptions
                      .map((g) => DropdownMenuItem(value: g, child: Text(g)))
                      .toList(),
                  onChanged: (v) => setState(() => _gender = v),
                ),
                const SizedBox(height: 12),
                DropdownButtonFormField<String>(
                  initialValue: _skinType,
                  decoration: const InputDecoration(
                    labelText: 'Loại da',
                    border: OutlineInputBorder(),
                  ),
                  items: _skinTypeOptions
                      .map((s) => DropdownMenuItem(value: s, child: Text(s)))
                      .toList(),
                  onChanged: (v) => setState(() => _skinType = v),
                ),
                const SizedBox(height: 12),
                TextField(
                  controller: _noteController,
                  maxLines: 3,
                  decoration: const InputDecoration(
                    labelText: 'Ghi chú sức khỏe',
                    border: OutlineInputBorder(),
                  ),
                ),
                const SizedBox(height: 20),
                const Text(
                  'Nhóm đối tượng cần chú ý',
                  style: TextStyle(fontSize: 16, fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 4),
                const Text(
                  'Hệ thống sẽ ưu tiên cảnh báo các thành phần không phù hợp với nhóm bạn chọn.',
                  style: TextStyle(color: Colors.black54, fontSize: 13),
                ),
                const SizedBox(height: 8),
                if (_watchGroups.isEmpty)
                  const Text('Không có dữ liệu nhóm đối tượng cảnh báo.'),
                ..._watchGroups.map((group) {
                  return CheckboxListTile(
                    value: group.isSelected,
                    title: Text(group.name),
                    subtitle: Text(
                      group.description?.isNotEmpty == true ? group.description! : group.code,
                    ),
                    onChanged: (checked) {
                      setState(() => group.isSelected = checked ?? false);
                    },
                  );
                }),
                if (_error != null) ...[
                  const SizedBox(height: 10),
                  Text(_error!, style: const TextStyle(color: Colors.red)),
                ],
                const SizedBox(height: 16),
                ElevatedButton(
                  onPressed: _saving ? null : _save,
                  style: ElevatedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
                  child: _saving
                      ? const SizedBox(
                          height: 20,
                          width: 20,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Text('Lưu thay đổi'),
                ),
              ],
            ),
    );
  }
}
