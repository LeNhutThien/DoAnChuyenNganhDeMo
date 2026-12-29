import 'package:flutter/material.dart';
import '../../models/history_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../auth/login_screen.dart';
import 'product_detail_screen.dart';

class FavoritesScreen extends StatefulWidget {
  const FavoritesScreen({super.key});

  @override
  State<FavoritesScreen> createState() => _FavoritesScreenState();
}

class _FavoritesScreenState extends State<FavoritesScreen> {
  final _api = ApiService();
  bool _loading = true;
  bool _isGuest = false;
  String? _error;
  List<FavoriteItem> _items = [];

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
      final items = await _api.getFavorites();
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

  Future<void> _removeFavorite(FavoriteItem item) async {
    try {
      await _api.removeFavorite(item.product.id);
      if (!mounted) return;
      setState(() => _items.removeWhere((x) => x.product.id == item.product.id));
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Đã bỏ "${item.product.name}" khỏi yêu thích.')),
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

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Sản phẩm yêu thích')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _isGuest
              ? Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Column(
                      mainAxisAlignment: MainAxisAlignment.center,
                      children: [
                        const Icon(Icons.favorite_border, size: 64, color: Colors.pink),
                        const SizedBox(height: 12),
                        const Text(
                          'Đăng nhập để lưu và xem sản phẩm yêu thích',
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
                                Center(child: Text('Bạn chưa có sản phẩm yêu thích nào.')),
                              ],
                            )
                          : ListView.builder(
                              padding: const EdgeInsets.all(12),
                              itemCount: _items.length,
                              itemBuilder: (_, index) {
                                final item = _items[index];
                                final p = item.product;
                                return Card(
                                  child: ListTile(
                                    leading: const CircleAvatar(
                                      child: Icon(Icons.shopping_bag_outlined),
                                    ),
                                    title: Text(p.name, style: const TextStyle(fontWeight: FontWeight.w600)),
                                    subtitle: Text(
                                      [
                                        if (p.brand != null && p.brand!.isNotEmpty) p.brand!,
                                        p.categoryName,
                                      ].join(' • '),
                                    ),
                                    trailing: IconButton(
                                      icon: const Icon(Icons.favorite, color: Colors.pink),
                                      tooltip: 'Bỏ yêu thích',
                                      onPressed: () => _removeFavorite(item),
                                    ),
                                    onTap: () async {
                                      await Navigator.push(
                                        context,
                                        MaterialPageRoute(
                                          builder: (_) => ProductDetailScreen(productId: p.id),
                                        ),
                                      );
                                      _loadData();
                                    },
                                  ),
                                );
                              },
                            ),
                    ),
    );
  }
}
