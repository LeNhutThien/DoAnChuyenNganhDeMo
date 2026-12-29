import 'package:flutter/material.dart';
import '../../models/product_models.dart';
import '../../services/api_service.dart';
import 'favorites_screen.dart';
import 'product_detail_screen.dart';

class SearchScreen extends StatefulWidget {
  const SearchScreen({super.key});

  @override
  State<SearchScreen> createState() => _SearchScreenState();
}

class _SearchScreenState extends State<SearchScreen> {
  final _searchController = TextEditingController();
  final _api = ApiService();

  String? _selectedType; // null | THUC_PHAM | MY_PHAM
  bool _loading = true;
  bool _loadingMore = false;
  String? _error;

  List<ProductSummary> _items = [];
  int _page = 1;
  int _totalPages = 1;
  int _totalCount = 0;

  @override
  void initState() {
    super.initState();
    _search(reset: true);
  }

  @override
  void dispose() {
    _searchController.dispose();
    super.dispose();
  }

  Future<void> _search({bool reset = true}) async {
    if (reset) {
      setState(() {
        _loading = true;
        _error = null;
        _page = 1;
      });
    } else {
      if (_loadingMore || _page >= _totalPages) return;
      setState(() => _loadingMore = true);
    }

    final targetPage = reset ? 1 : _page + 1;
    try {
      final result = await _api.searchProducts(
        q: _searchController.text.trim(),
        type: _selectedType,
        page: targetPage,
        pageSize: 15,
      );
      if (!mounted) return;
      setState(() {
        if (reset) {
          _items = result.items;
        } else {
          _items.addAll(result.items);
        }
        _page = result.page;
        _totalPages = result.totalPages;
        _totalCount = result.totalCount;
      });
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = e.toString());
    } finally {
      if (mounted) {
        setState(() {
          _loading = false;
          _loadingMore = false;
        });
      }
    }
  }

  String _typeLabel(String code) {
    if (code == 'THUC_PHAM') return 'Thực phẩm';
    if (code == 'MY_PHAM') return 'Mỹ phẩm';
    return code;
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Tìm kiếm sản phẩm'),
        actions: [
          IconButton(
            tooltip: 'Sản phẩm yêu thích',
            icon: const Icon(Icons.favorite_outline),
            onPressed: () => Navigator.push(
              context,
              MaterialPageRoute(builder: (_) => const FavoritesScreen()),
            ),
          ),
        ],
      ),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(12, 12, 12, 6),
            child: TextField(
              controller: _searchController,
              textInputAction: TextInputAction.search,
              onSubmitted: (_) => _search(reset: true),
              decoration: InputDecoration(
                hintText: 'Nhập tên sản phẩm, thương hiệu hoặc mã vạch...',
                prefixIcon: const Icon(Icons.search),
                border: const OutlineInputBorder(),
                suffixIcon: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    if (_searchController.text.isNotEmpty)
                      IconButton(
                        icon: const Icon(Icons.clear),
                        onPressed: () {
                          _searchController.clear();
                          _search(reset: true);
                        },
                      ),
                    IconButton(
                      icon: const Icon(Icons.arrow_forward),
                      onPressed: () => _search(reset: true),
                    ),
                  ],
                ),
              ),
              onChanged: (_) => setState(() {}),
            ),
          ),
          SingleChildScrollView(
            scrollDirection: Axis.horizontal,
            padding: const EdgeInsets.symmetric(horizontal: 12),
            child: Row(
              children: [
                FilterChip(
                  label: const Text('Tất cả'),
                  selected: _selectedType == null,
                  onSelected: (_) {
                    setState(() => _selectedType = null);
                    _search(reset: true);
                  },
                ),
                const SizedBox(width: 8),
                FilterChip(
                  label: const Text('Thực phẩm'),
                  selected: _selectedType == 'THUC_PHAM',
                  onSelected: (_) {
                    setState(() => _selectedType = 'THUC_PHAM');
                    _search(reset: true);
                  },
                ),
                const SizedBox(width: 8),
                FilterChip(
                  label: const Text('Mỹ phẩm'),
                  selected: _selectedType == 'MY_PHAM',
                  onSelected: (_) {
                    setState(() => _selectedType = 'MY_PHAM');
                    _search(reset: true);
                  },
                ),
                const SizedBox(width: 12),
                Text(
                  '$_totalCount kết quả',
                  style: const TextStyle(color: Colors.black54, fontSize: 13),
                ),
              ],
            ),
          ),
          const Divider(height: 12),
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : _error != null
                    ? Center(
                        child: Padding(
                          padding: const EdgeInsets.all(16),
                          child: Text(_error!, style: const TextStyle(color: Colors.red)),
                        ),
                      )
                    : RefreshIndicator(
                        onRefresh: () => _search(reset: true),
                        child: _items.isEmpty
                            ? ListView(
                                children: const [
                                  SizedBox(height: 80),
                                  Center(child: Text('Không tìm thấy sản phẩm phù hợp.')),
                                ],
                              )
                            : ListView.builder(
                                padding: const EdgeInsets.all(12),
                                itemCount: _items.length + (_page < _totalPages ? 1 : 0),
                                itemBuilder: (_, index) {
                                  if (index == _items.length) {
                                    return Padding(
                                      padding: const EdgeInsets.symmetric(vertical: 12),
                                      child: Center(
                                        child: OutlinedButton(
                                          onPressed: _loadingMore
                                              ? null
                                              : () => _search(reset: false),
                                          child: _loadingMore
                                              ? const SizedBox(
                                                  height: 18,
                                                  width: 18,
                                                  child: CircularProgressIndicator(strokeWidth: 2),
                                                )
                                              : Text('Xem thêm (${_items.length}/$_totalCount)'),
                                        ),
                                      ),
                                    );
                                  }

                                  final p = _items[index];
                                  return Card(
                                    child: ListTile(
                                      leading: CircleAvatar(
                                        backgroundColor: Colors.teal.shade50,
                                        backgroundImage:
                                            (p.imageUrl != null && p.imageUrl!.startsWith('http'))
                                                ? NetworkImage(p.imageUrl!)
                                                : null,
                                        child: (p.imageUrl == null || !p.imageUrl!.startsWith('http'))
                                            ? Icon(
                                                p.productTypeCode == 'MY_PHAM'
                                                    ? Icons.face_retouching_natural
                                                    : Icons.fastfood_outlined,
                                                color: Colors.teal,
                                              )
                                            : null,
                                      ),
                                      title: Text(
                                        p.name,
                                        style: const TextStyle(fontWeight: FontWeight.w600),
                                      ),
                                      subtitle: Text(
                                        [
                                          _typeLabel(p.productTypeCode),
                                          p.categoryName,
                                          if (p.brand != null && p.brand!.isNotEmpty) p.brand!,
                                          if (p.barcode != null && p.barcode!.isNotEmpty) p.barcode!,
                                        ].join(' • '),
                                        maxLines: 2,
                                        overflow: TextOverflow.ellipsis,
                                      ),
                                      trailing: Icon(
                                        p.verificationStatus == 'DA_XAC_MINH'
                                            ? Icons.verified
                                            : Icons.chevron_right,
                                        color: p.verificationStatus == 'DA_XAC_MINH'
                                            ? Colors.teal
                                            : null,
                                      ),
                                      onTap: () => Navigator.push(
                                        context,
                                        MaterialPageRoute(
                                          builder: (_) => ProductDetailScreen(productId: p.id),
                                        ),
                                      ),
                                    ),
                                  );
                                },
                              ),
                      ),
          ),
        ],
      ),
    );
  }
}
