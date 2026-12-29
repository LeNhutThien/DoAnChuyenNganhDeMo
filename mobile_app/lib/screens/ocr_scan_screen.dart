import 'package:flutter/material.dart';
import 'package:google_mlkit_text_recognition/google_mlkit_text_recognition.dart';
import 'package:image_picker/image_picker.dart';
import '../services/api_service.dart';
import 'result_screen.dart';

class OcrScanScreen extends StatefulWidget {
  const OcrScanScreen({super.key});

  @override
  State<OcrScanScreen> createState() => _OcrScanScreenState();
}

class _OcrScanScreenState extends State<OcrScanScreen> {
  final _textController = TextEditingController();
  final _picker = ImagePicker();
  final _textRecognizer = TextRecognizer(script: TextRecognitionScript.latin);
  final _api = ApiService();

  int _productTypeId = 1; // 1: Thực phẩm, 2: Mỹ phẩm (tùy ID trong DB)
  bool _loading = false;
  String? _error;

  @override
  void dispose() {
    _textController.dispose();
    _textRecognizer.close();
    super.dispose();
  }

  Future<void> _pickAndRecognize(ImageSource source) async {
    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final file = await _picker.pickImage(source: source, imageQuality: 85);
      if (file == null) {
        setState(() => _loading = false);
        return;
      }

      final inputImage = InputImage.fromFilePath(file.path);
      final recognized = await _textRecognizer.processImage(inputImage);

      if (!mounted) return;
      setState(() {
        _textController.text = recognized.text.trim();
        if (_textController.text.isEmpty) {
          _error = 'Không nhận diện được chữ từ ảnh. Hãy thử chụp rõ hơn.';
        }
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = 'Lỗi OCR: $e');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _analyze() async {
    final text = _textController.text.trim();
    if (text.isEmpty) {
      setState(() => _error = 'Vui lòng chụp ảnh hoặc nhập bảng thành phần.');
      return;
    }

    setState(() {
      _loading = true;
      _error = null;
    });

    try {
      final result = await _api.analyzeText(text, productTypeId: _productTypeId);
      if (!mounted) return;
      await Navigator.push(
        context,
        MaterialPageRoute(
          builder: (_) => ResultScreen(result: result, rawOcrText: text),
        ),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString().replaceFirst('Exception: ', ''));
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Quét bảng thành phần (OCR)')),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Row(
              children: [
                Expanded(
                  child: OutlinedButton.icon(
                    onPressed: _loading ? null : () => _pickAndRecognize(ImageSource.camera),
                    icon: const Icon(Icons.camera_alt),
                    label: const Text('Chụp ảnh'),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: OutlinedButton.icon(
                    onPressed: _loading ? null : () => _pickAndRecognize(ImageSource.gallery),
                    icon: const Icon(Icons.photo_library),
                    label: const Text('Chọn từ thư viện'),
                  ),
                ),
              ],
            ),
            const SizedBox(height: 12),
            DropdownButtonFormField<int>(
              initialValue: _productTypeId,
              decoration: const InputDecoration(
                labelText: 'Loại sản phẩm',
                border: OutlineInputBorder(),
              ),
              items: const [
                DropdownMenuItem(value: 1, child: Text('Thực phẩm')),
                DropdownMenuItem(value: 2, child: Text('Mỹ phẩm')),
              ],
              onChanged: (v) {
                if (v != null) setState(() => _productTypeId = v);
              },
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _textController,
              maxLines: 8,
              decoration: const InputDecoration(
                labelText: 'Nội dung bảng thành phần',
                hintText: 'Văn bản OCR sẽ hiện ở đây để bạn kiểm tra/sửa trước khi gửi...',
                border: OutlineInputBorder(),
              ),
            ),
            if (_error != null) ...[
              const SizedBox(height: 10),
              Text(_error!, style: const TextStyle(color: Colors.red)),
            ],
            const SizedBox(height: 16),
            ElevatedButton(
              onPressed: _loading ? null : _analyze,
              child: _loading
                  ? const SizedBox(
                      height: 20,
                      width: 20,
                      child: CircularProgressIndicator(strokeWidth: 2),
                    )
                  : const Text('Phân tích thành phần'),
            ),
          ],
        ),
      ),
    );
  }
}
