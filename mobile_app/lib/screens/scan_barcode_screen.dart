import 'package:flutter/material.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import '../services/api_service.dart';
import 'contribution/contribution_form_screen.dart';
import 'login_screen.dart';
import 'ocr_scan_screen.dart';
import 'result_screen.dart';

class ScanBarcodeScreen extends StatefulWidget {
  const ScanBarcodeScreen({super.key});

  @override
  State<ScanBarcodeScreen> createState() => _ScanBarcodeScreenState();
}

class _ScanBarcodeScreenState extends State<ScanBarcodeScreen> {
  final _barcodeController = TextEditingController();
  final _scannerController = MobileScannerController();
  final _api = ApiService();

  bool _loading = false;
  bool _handledScan = false;
  String? _error;

  @override
  void dispose() {
    _barcodeController.dispose();
    _scannerController.dispose();
    super.dispose();
  }

  Future<void> _lookupBarcode(String code) async {
    final trimmed = code.trim();
    if (trimmed.isEmpty || _loading) return;

    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final result = await _api.analyzeBarcode(trimmed);
      if (!mounted) return;
      await Navigator.push(
        context,
        MaterialPageRoute(
          builder: (_) => ResultScreen(result: result, scannedBarcode: trimmed),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString().replaceFirst('Exception: ', ''));
    } finally {
      if (mounted) {
        setState(() {
          _loading = false;
          _handledScan = false;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Quét mã vạch'),
        actions: [
          IconButton(
            tooltip: 'Chụp ảnh OCR',
            icon: const Icon(Icons.document_scanner_outlined),
            onPressed: () {
              Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const OcrScanScreen()),
              );
            },
          ),
          IconButton(
            tooltip: 'Đăng xuất',
            icon: const Icon(Icons.logout),
            onPressed: () async {
              final navigator = Navigator.of(context);
              await _api.logout();
              if (!mounted) return;
              navigator.pushReplacement(
                MaterialPageRoute(builder: (_) => const LoginScreen()),
              );
            },
          ),
        ],
      ),
      body: Column(
        children: [
          Expanded(
            flex: 3,
            child: Stack(
              children: [
                MobileScanner(
                  controller: _scannerController,
                  onDetect: (capture) {
                    if (_handledScan || _loading) return;
                    final code = capture.barcodes.firstOrNull?.rawValue;
                    if (code != null && code.trim().isNotEmpty) {
                      _handledScan = true;
                      _barcodeController.text = code.trim();
                      _lookupBarcode(code);
                    }
                  },
                ),
                if (_loading)
                  const ColoredBox(
                    color: Colors.black45,
                    child: Center(child: CircularProgressIndicator(color: Colors.white)),
                  ),
              ],
            ),
          ),
          Padding(
            padding: const EdgeInsets.all(16),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _barcodeController,
                        decoration: const InputDecoration(
                          labelText: 'Hoặc nhập mã vạch để test',
                          hintText: 'VD: 8939990000016',
                          border: OutlineInputBorder(),
                        ),
                      ),
                    ),
                    const SizedBox(width: 8),
                    ElevatedButton(
                      onPressed: _loading ? null : () => _lookupBarcode(_barcodeController.text),
                      child: const Text('Tra cứu'),
                    ),
                  ],
                ),
                if (_error != null) ...[
                  const SizedBox(height: 8),
                  Text(_error!, style: const TextStyle(color: Colors.red)),
                  const SizedBox(height: 6),
                  OutlinedButton.icon(
                    onPressed: () {
                      Navigator.push(
                        context,
                        MaterialPageRoute(
                          builder: (_) => ContributionFormScreen(
                            initialBarcode: _barcodeController.text.trim(),
                          ),
                        ),
                      );
                    },
                    icon: const Icon(Icons.add_box_outlined),
                    label: const Text('Đóng góp sản phẩm này'),
                  ),
                ],
              ],
            ),
          ),
        ],
      ),
    );
  }
}
