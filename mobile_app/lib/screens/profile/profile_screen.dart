import 'package:flutter/material.dart';
import '../../config.dart';
import '../../models/user_models.dart';
import '../../services/api_client.dart';
import '../../services/api_service.dart';
import '../../widgets/server_config_dialog.dart';
import '../auth/change_password_screen.dart';
import '../auth/login_screen.dart';
import '../auth/register_screen.dart';
import '../contribution/my_contributions_screen.dart';
import '../history/history_screen.dart';
import '../product/favorites_screen.dart';
import 'allergy_screen.dart';
import 'health_profile_screen.dart';

class ProfileScreen extends StatefulWidget {
  final VoidCallback? onAuthChanged;

  const ProfileScreen({super.key, this.onAuthChanged});

  @override
  State<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends State<ProfileScreen> {
  final _api = ApiService();
  bool _loading = true;
  UserAccount? _user;

  @override
  void initState() {
    super.initState();
    _loadSession();
  }

  Future<void> _loadSession() async {
    setState(() => _loading = true);
    final loggedIn = await _api.isLoggedIn();
    final user = loggedIn ? await _api.getCurrentUser() : null;
    if (!mounted) return;
    setState(() {
      _user = user;
      _loading = false;
    });
  }

  Future<void> _openLogin() async {
    final result = await Navigator.push<bool>(
      context,
      MaterialPageRoute(builder: (_) => const LoginScreen(popOnSuccess: true)),
    );
    if (result == true) {
      await _loadSession();
      widget.onAuthChanged?.call();
    }
  }

  Future<void> _openRegister() async {
    final result = await Navigator.push<bool>(
      context,
      MaterialPageRoute(builder: (_) => const RegisterScreen(popOnSuccess: true)),
    );
    if (result == true) {
      await _loadSession();
      widget.onAuthChanged?.call();
    }
  }

  Future<void> _logout() async {
    await _api.logout();
    if (!mounted) return;
    await _loadSession();
    widget.onAuthChanged?.call();
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(
      const SnackBar(content: Text('Đã đăng xuất. Bạn đang sử dụng ở chế độ Khách.')),
    );
  }

  Future<void> _confirmDeleteAccount() async {
    final passwordController = TextEditingController();
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Xóa tài khoản & dữ liệu cá nhân'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const Text(
              'Hành động này sẽ xóa hồ sơ sức khỏe, danh sách dị ứng, nhóm cần chú ý, lịch sử quét và sản phẩm yêu thích của bạn. Không thể hoàn tác.',
              style: TextStyle(color: Colors.red),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: passwordController,
              obscureText: true,
              decoration: const InputDecoration(
                labelText: 'Nhập mật khẩu để xác nhận',
                border: OutlineInputBorder(),
              ),
            ),
          ],
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(ctx, false),
            child: const Text('Hủy'),
          ),
          ElevatedButton(
            style: ElevatedButton.styleFrom(backgroundColor: Colors.red, foregroundColor: Colors.white),
            onPressed: () => Navigator.pop(ctx, true),
            child: const Text('Xóa vĩnh viễn'),
          ),
        ],
      ),
    );

    if (confirmed != true) {
      passwordController.dispose();
      return;
    }

    final password = passwordController.text;
    passwordController.dispose();

    if (password.isEmpty) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Vui lòng nhập mật khẩu để xác nhận.')),
      );
      return;
    }

    try {
      await _api.deleteAccount(password);
      if (!mounted) return;
      await _loadSession();
      widget.onAuthChanged?.call();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        const SnackBar(content: Text('Đã xóa tài khoản và dữ liệu cá nhân.')),
      );
    } on UnauthorizedException catch (e) {
      if (!mounted) return;
      await _loadSession();
      widget.onAuthChanged?.call();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.message)));
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(e.toString())));
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_loading) {
      return const Scaffold(body: Center(child: CircularProgressIndicator()));
    }

    if (_user == null) {
      return Scaffold(
        appBar: AppBar(
          title: const Text('Tài khoản'),
          actions: [
            IconButton(
              tooltip: 'Cấu hình máy chủ API',
              icon: const Icon(Icons.settings_outlined),
              onPressed: () async {
                await showServerConfigDialog(context);
                if (mounted) setState(() {});
              },
            ),
          ],
        ),
        body: Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisAlignment: MainAxisAlignment.center,
              crossAxisAlignment: CrossAxisAlignment.stretch,
              children: [
                const Icon(Icons.person_outline, size: 72, color: Colors.teal),
                const SizedBox(height: 12),
                const Text(
                  'Bạn đang dùng chế độ Khách',
                  textAlign: TextAlign.center,
                  style: TextStyle(fontSize: 20, fontWeight: FontWeight.bold),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Đăng nhập để lưu hồ sơ dị ứng, nhóm đối tượng cần chú ý, lịch sử quét và danh sách sản phẩm yêu thích.',
                  textAlign: TextAlign.center,
                  style: TextStyle(color: Colors.black54),
                ),
                const SizedBox(height: 20),
                ElevatedButton(
                  onPressed: _openLogin,
                  style: ElevatedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
                  child: const Text('Đăng nhập'),
                ),
                const SizedBox(height: 10),
                OutlinedButton(
                  onPressed: _openRegister,
                  style: OutlinedButton.styleFrom(padding: const EdgeInsets.symmetric(vertical: 14)),
                  child: const Text('Đăng ký tài khoản mới'),
                ),
                const SizedBox(height: 16),
                ListTile(
                  leading: const Icon(Icons.dns_outlined, color: Colors.teal),
                  title: const Text('Địa chỉ server API'),
                  subtitle: Text(ApiConfig.baseUrl),
                  trailing: const Icon(Icons.chevron_right),
                  onTap: () async {
                    await showServerConfigDialog(context);
                    if (mounted) setState(() {});
                  },
                ),
              ],
            ),
          ),
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: const Text('Tài khoản & Hồ sơ'),
        actions: [
          IconButton(
            tooltip: 'Cấu hình máy chủ API',
            icon: const Icon(Icons.settings_outlined),
            onPressed: () async {
              await showServerConfigDialog(context);
              if (mounted) setState(() {});
            },
          ),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: _loadSession,
        child: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            Card(
              child: ListTile(
                leading: CircleAvatar(
                  backgroundColor: Colors.teal.shade100,
                  child: const Icon(Icons.person, color: Colors.teal),
                ),
                title: Text(_user!.fullName, style: const TextStyle(fontWeight: FontWeight.bold)),
                subtitle: Text(_user!.email),
              ),
            ),
            const SizedBox(height: 12),
            ListTile(
              leading: const Icon(Icons.health_and_safety_outlined, color: Colors.teal),
              title: const Text('Hồ sơ sức khỏe & Nhóm cần chú ý'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const HealthProfileScreen()),
              ),
            ),
            ListTile(
              leading: const Icon(Icons.warning_amber_outlined, color: Colors.orange),
              title: const Text('Quản lý dị ứng'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const AllergyScreen()),
              ),
            ),
            ListTile(
              leading: const Icon(Icons.history),
              title: const Text('Lịch sử quét'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const HistoryScreen()),
              ),
            ),
            ListTile(
              leading: const Icon(Icons.favorite_border, color: Colors.pink),
              title: const Text('Sản phẩm yêu thích'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const FavoritesScreen()),
              ),
            ),
            ListTile(
              leading: const Icon(Icons.add_box_outlined),
              title: const Text('Đóng góp của tôi'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const MyContributionsScreen()),
              ),
            ),
            const Divider(),
            ListTile(
              leading: const Icon(Icons.dns_outlined, color: Colors.teal),
              title: const Text('Địa chỉ server API'),
              subtitle: Text(ApiConfig.baseUrl),
              trailing: const Icon(Icons.chevron_right),
              onTap: () async {
                await showServerConfigDialog(context);
                if (mounted) setState(() {});
              },
            ),
            ListTile(
              leading: const Icon(Icons.lock_reset),
              title: const Text('Đổi mật khẩu'),
              trailing: const Icon(Icons.chevron_right),
              onTap: () => Navigator.push(
                context,
                MaterialPageRoute(builder: (_) => const ChangePasswordScreen()),
              ),
            ),
            ListTile(
              leading: const Icon(Icons.logout),
              title: const Text('Đăng xuất'),
              onTap: _logout,
            ),
            const SizedBox(height: 12),
            OutlinedButton.icon(
              style: OutlinedButton.styleFrom(
                foregroundColor: Colors.red,
                side: const BorderSide(color: Colors.red),
                padding: const EdgeInsets.symmetric(vertical: 12),
              ),
              onPressed: _confirmDeleteAccount,
              icon: const Icon(Icons.delete_forever),
              label: const Text('Xóa tài khoản & dữ liệu cá nhân'),
            ),
          ],
        ),
      ),
    );
  }
}
