import 'package:flutter/material.dart';
import 'package:http/http.dart' as http;
import '../config.dart';

Future<bool> showServerConfigDialog(BuildContext context) async {
  final result = await showDialog<bool>(
    context: context,
    builder: (_) => const _ServerConfigDialog(),
  );
  return result == true;
}

class _ServerConfigDialog extends StatefulWidget {
  const _ServerConfigDialog();

  @override
  State<_ServerConfigDialog> createState() => _ServerConfigDialogState();
}

class _ServerConfigDialogState extends State<_ServerConfigDialog> {
  late final TextEditingController _urlController;
  bool _testing = false;
  bool _saving = false;
  String? _statusMessage;
  bool _statusSuccess = false;

  @override
  void initState() {
    super.initState();
    _urlController = TextEditingController(text: ApiConfig.baseUrl);
  }

  @override
  void dispose() {
    _urlController.dispose();
    super.dispose();
  }

  Future<void> _testConnection() async {
    String normalized;
    try {
      normalized = ApiConfig.normalizeUrl(_urlController.text);
    } on FormatException catch (e) {
      setState(() {
        _statusSuccess = false;
        _statusMessage = e.message;
      });
      return;
    }

    setState(() {
      _testing = true;
      _statusMessage = null;
    });

    try {
      final uri = Uri.parse('$normalized/api/products?page=1&pageSize=1');
      final response = await http
          .get(uri, headers: {'Accept': 'application/json'})
          .timeout(const Duration(seconds: 5));

      if (!mounted) return;
      if (response.statusCode >= 200 && response.statusCode < 300) {
        setState(() {
          _statusSuccess = true;
          _statusMessage = 'Kết nối thành công (HTTP ${response.statusCode}).';
        });
      } else {
        setState(() {
          _statusSuccess = false;
          _statusMessage = 'Server phản hồi HTTP ${response.statusCode}.';
        });
      }
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _statusSuccess = false;
        _statusMessage = 'Không kết nối được: $e';
      });
    } finally {
      if (mounted) setState(() => _testing = false);
    }
  }

  Future<void> _save() async {
    setState(() => _saving = true);
    try {
      final savedUrl = await ApiConfig.setBaseUrl(_urlController.text);
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Đã lưu địa chỉ server: $savedUrl')),
      );
      Navigator.pop(context, true);
    } on FormatException catch (e) {
      if (!mounted) return;
      setState(() {
        _statusSuccess = false;
        _statusMessage = e.message;
        _saving = false;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() {
        _statusSuccess = false;
        _statusMessage = 'Lỗi lưu cấu hình: $e';
        _saving = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return AlertDialog(
      title: const Text('Cấu hình máy chủ API'),
      content: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            TextField(
              controller: _urlController,
              keyboardType: TextInputType.url,
              decoration: const InputDecoration(
                labelText: 'Địa chỉ server API',
                hintText: 'http://127.0.0.1:62293 hoặc https://...',
                border: OutlineInputBorder(),
              ),
            ),
            const SizedBox(height: 10),
            Wrap(
              spacing: 8,
              runSpacing: 6,
              children: [
                ActionChip(
                  label: const Text('USB (127.0.0.1:62293)'),
                  onPressed: () {
                    _urlController.text = ApiConfig.usbDefaultUrl;
                    setState(() => _statusMessage = null);
                  },
                ),
                ActionChip(
                  label: const Text('Máy ảo (10.0.2.2:62293)'),
                  onPressed: () {
                    _urlController.text = ApiConfig.emulatorDefaultUrl;
                    setState(() => _statusMessage = null);
                  },
                ),
              ],
            ),
            const SizedBox(height: 10),
            OutlinedButton.icon(
              onPressed: _testing || _saving ? null : _testConnection,
              icon: _testing
                  ? const SizedBox(
                      height: 16,
                      width: 16,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Icon(Icons.wifi_tethering),
              label: const Text('Kiểm tra kết nối'),
            ),
            if (_statusMessage != null) ...[
              const SizedBox(height: 8),
              Text(
                _statusMessage!,
                style: TextStyle(
                  fontSize: 13,
                  color: _statusSuccess ? Colors.green.shade700 : Colors.red,
                ),
              ),
            ],
          ],
        ),
      ),
      actions: [
        TextButton(
          onPressed: _saving ? null : () => Navigator.pop(context, false),
          child: const Text('Đóng'),
        ),
        ElevatedButton(
          onPressed: _saving ? null : _save,
          child: const Text('Lưu'),
        ),
      ],
    );
  }
}
