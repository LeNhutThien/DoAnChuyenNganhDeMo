import 'dart:io';
import 'package:flutter/material.dart';
import 'package:image_picker/image_picker.dart';
import '../../models/product_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import 'my_contributions_screen.dart';

class ContributionFormScreen extends StatefulWidget {
  final String? initialBarcode;
  final String? initialOcrText;
  final String? initialProductTypeCode;

  const ContributionFormScreen({
    super.key,
    this.initialBarcode,
    this.initialOcrText,
    this.initialProductTypeCode,
  });

  @override
  State<ContributionFormScreen> createState() => _ContributionFormScreenState();
}

class _ContributionFormScreenState extends State<ContributionFormScreen> {
  static const int _maxImages = 5;
  static const int _maxFileBytes = 5 * 1024 * 1024;
  static const List<String> _allowedExts = ['.jpg', '.jpeg', '.png', '.webp'];

  final _formKey = GlobalKey<FormState>();
  final _api = ApiService();
  final _picker = ImagePicker();

  late final TextEditingController _barcodeController;
  final _nameController = TextEditingController();
  final _brandController = TextEditingController();
  final _manufacturerController = TextEditingController();
  final _originController = TextEditingController();
  late final TextEditingController _ingredientsController;

  String _productTypeCode = 'THUC_PHAM';
  List<CategoryItem> _categories = [];
  int? _selectedCategoryId;
  final List<XFile> _selectedImages = [];

  bool _loadingCategories = true;
  bool _submitting = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _barcodeController = TextEditingController(text: widget.initialBarcode ?? '');
    _ingredientsController = TextEditingController(text: widget.initialOcrText ?? '');
    if (widget.initialProductTypeCode == 'MY_PHAM' || widget.initialProductTypeCode == 'THUC_PHAM') {
      _productTypeCode = widget.initialProductTypeCode!;
    }
    _loadCategories();
  }

  @override
  void dispose() {
    _barcodeController.dispose();
    _nameController.dispose();
    _brandController.dispose();
    _manufacturerController.dispose();
    _originController.dispose();
    _ingredientsController.dispose();
    super.dispose();
  }

  Future<void> _loadCategories() async {
    setState(() => _loadingCategories = true);
    try {
      final items = await _api.getCategories(type: _productTypeCode);
      if (!mounted) return;
      setState(() {
        _categories = items;
        _selectedCategoryId = items.isNotEmpty ? items.first.id : null;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = 'Không tải được danh mục: $e');
    } finally {
      if (mounted) setState(() => _loadingCategories = false);
    }
  }

  Future<void> _pickImages(ImageSource source) async {
    if (_selectedImages.length >= _maxImages) {
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Chỉ được chọn tối đa 5 ảnh bao bì.')),
      );
      return;
    }

    try {
      final List<XFile> picked;
      if (source == ImageSource.gallery) {
        picked = await _picker.pickMultiImage(imageQuality: 85);
      } else {
        final single = await _picker.pickImage(source: ImageSource.camera, imageQuality: 85);
        picked = single != null ? [single] : [];
      }
      if (picked.isEmpty) return;

      for (final file in picked) {
        if (_selectedImages.length >= _maxImages) {
          if (!mounted) return;
          ScaffoldMessenger.of(context).showSnackBar(
            const SnackBar(content: Text('Đã đạt giới hạn tối đa 5 ảnh.')),
          );
          break;
        }
        final lower = file.path.toLowerCase();
        if (!_allowedExts.any((ext) => lower.endsWith(ext))) {
          if (!mounted) return;
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Ảnh "${file.name}" không đúng định dạng JPG, PNG, WEBP.')),
          );
          continue;
        }
        final size = await File(file.path).length();
        if (size > _maxFileBytes) {
          if (!mounted) return;
          ScaffoldMessenger.of(context).showSnackBar(
            SnackBar(content: Text('Ảnh "${file.name}" vượt quá giới hạn 5 MB.')),
          );
          continue;
        }
        setState(() => _selectedImages.add(file));
      }
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Lỗi chọn ảnh: $e')));
    }
  }

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    if (_selectedCategoryId == null) {
      setState(() => _error = 'Vui lòng chọn danh mục sản phẩm.');
      return;
    }

    final loggedIn = await _api.isLoggedIn();
    if (!loggedIn) {
      if (!mounted) return;
      final goLogin = await showDialog<bool>(
        context: context,
        builder: (ctx) => AlertDialog(
          title: const Text('Yêu cầu đăng nhập'),
          content: const Text('Bạn cần đăng nhập để gửi đóng góp sản phẩm cho quản trị viên duyệt.'),
          actions: [
            TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Hủy')),
            ElevatedButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Đăng nhập')),
          ],
        ),
      );
      if (goLogin != true || !mounted) return;
      final ok = await Navigator.push<bool>(
        context,
        MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
      );
      if (ok != true || !mounted) return;
    }

    setState(() {
      _submitting = true;
      _error = null;
    });

    try {
      await _api.createContribution(
        barcode: _barcodeController.text.trim(),
        productType: _productTypeCode,
        productName: _nameController.text.trim(),
        categoryId: _selectedCategoryId!,
        brand: _brandController.text.trim(),
        manufacturer: _manufacturerController.text.trim(),
        origin: _originController.text.trim(),
        rawIngredients: _ingredientsController.text.trim(),
        imagePaths: _selectedImages.map((e) => e.path).toList(),
      );
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(
          content: Text('Đã gửi đóng góp thành công! Quản trị viên sẽ kiểm duyệt trước khi công khai.'),
        ),
      );
      Navigator.pushReplacement(
        context,
        MaterialPageRoute(builder: (_) => const MyContributionsScreen()),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
      await Navigator.push<bool>(
        context,
        MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
      );
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) setState(() => _submitting = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Đóng góp sản phẩm mới')),
      body: SingleChildScrollView(
        padding: const EdgeInsets.all(16),
        child: Form(
          key: _formKey,
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              DropdownButtonFormField<String>(
                initialValue: _productTypeCode,
                decoration: const InputDecoration(
                  labelText: 'Loại sản phẩm *',
                  border: OutlineInputBorder(),
                ),
                items: const [
                  DropdownMenuItem(value: 'THUC_PHAM', child: Text('Thực phẩm')),
                  DropdownMenuItem(value: 'MY_PHAM', child: Text('Mỹ phẩm')),
                ],
                onChanged: (v) {
                  if (v != null && v != _productTypeCode) {
                    setState(() => _productTypeCode = v);
                    _loadCategories();
                  }
                },
              ),
              const SizedBox(height: 12),
              _loadingCategories
                  ? const LinearProgressIndicator()
                  : DropdownButtonFormField<int>(
                      initialValue: _selectedCategoryId,
                      isExpanded: true,
                      decoration: const InputDecoration(
                        labelText: 'Danh mục *',
                        border: OutlineInputBorder(),
                      ),
                      items: _categories
                          .map((c) => DropdownMenuItem(value: c.id, child: Text(c.name)))
                          .toList(),
                      onChanged: (v) => setState(() => _selectedCategoryId = v),
                    ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _nameController,
                decoration: const InputDecoration(
                  labelText: 'Tên sản phẩm *',
                  border: OutlineInputBorder(),
                ),
                validator: (v) =>
                    (v == null || v.trim().isEmpty) ? 'Vui lòng nhập tên sản phẩm.' : null,
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _barcodeController,
                decoration: const InputDecoration(
                  labelText: 'Mã vạch (tùy chọn)',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _brandController,
                decoration: const InputDecoration(
                  labelText: 'Thương hiệu',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _manufacturerController,
                decoration: const InputDecoration(
                  labelText: 'Nhà sản xuất',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _originController,
                decoration: const InputDecoration(
                  labelText: 'Xuất xứ',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 12),
              TextFormField(
                controller: _ingredientsController,
                maxLines: 5,
                decoration: const InputDecoration(
                  labelText: 'Nguyên văn bảng thành phần',
                  hintText: 'Nhập hoặc dán nguyên văn danh sách thành phần trên bao bì...',
                  border: OutlineInputBorder(),
                ),
              ),
              const SizedBox(height: 16),
              const Text(
                'Ảnh bao bì / bảng thành phần',
                style: TextStyle(fontWeight: FontWeight.bold),
              ),
              const Text(
                'Tối đa 5 ảnh, mỗi ảnh ≤ 5 MB (JPG, PNG, WEBP). Lưu riêng tư cho kiểm duyệt.',
                style: TextStyle(fontSize: 12, color: Colors.black54),
              ),
              const SizedBox(height: 8),
              Row(
                children: [
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _submitting ? null : () => _pickImages(ImageSource.camera),
                      icon: const Icon(Icons.camera_alt),
                      label: const Text('Chụp ảnh'),
                    ),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: OutlinedButton.icon(
                      onPressed: _submitting ? null : () => _pickImages(ImageSource.gallery),
                      icon: const Icon(Icons.photo_library),
                      label: const Text('Chọn ảnh'),
                    ),
                  ),
                ],
              ),
              if (_selectedImages.isNotEmpty) ...[
                const SizedBox(height: 10),
                Wrap(
                  spacing: 8,
                  runSpacing: 8,
                  children: List.generate(_selectedImages.length, (index) {
                    final img = _selectedImages[index];
                    return Stack(
                      children: [
                        ClipRRect(
                          borderRadius: BorderRadius.circular(8),
                          child: Image.file(
                            File(img.path),
                            width: 78,
                            height: 78,
                            fit: BoxFit.cover,
                          ),
                        ),
                        Positioned(
                          right: 0,
                          top: 0,
                          child: InkWell(
                            onTap: () => setState(() => _selectedImages.removeAt(index)),
                            child: const CircleAvatar(
                              radius: 11,
                              backgroundColor: Colors.black54,
                              child: Icon(Icons.close, size: 14, color: Colors.white),
                            ),
                          ),
                        ),
                      ],
                    );
                  }),
                ),
              ],
              if (_error != null) ...[
                const SizedBox(height: 12),
                Text(_error!, style: const TextStyle(color: Colors.red)),
              ],
              const SizedBox(height: 18),
              ElevatedButton(
                onPressed: _submitting ? null : _submit,
                style: ElevatedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
                child: _submitting
                    ? const SizedBox(
                        height: 20,
                        width: 20,
                        child: CircularProgressIndicator(strokeWidth: 2),
                      )
                    : const Text('Gửi đóng góp'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
