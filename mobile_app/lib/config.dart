import 'package:shared_preferences/shared_preferences.dart';

class ApiConfig {
  static const bool useAndroidEmulator = false;

  static const String usbDefaultUrl = 'http://127.0.0.1:62293';
  static const String emulatorDefaultUrl = 'http://10.0.2.2:62293';
  static const String _prefKey = 'api_base_url';

  static String _baseUrl = useAndroidEmulator ? emulatorDefaultUrl : usbDefaultUrl;

  static String get baseUrl => _baseUrl;

  static String normalizeUrl(String raw) {
    var trimmed = raw.trim();
    if (!trimmed.startsWith('http://') && !trimmed.startsWith('https://')) {
      throw const FormatException('URL phải bắt đầu bằng http:// hoặc https://');
    }
    while (trimmed.endsWith('/')) {
      trimmed = trimmed.substring(0, trimmed.length - 1);
    }
    final uri = Uri.tryParse(trimmed);
    if (uri == null || uri.host.isEmpty) {
      throw const FormatException('Địa chỉ URL không hợp lệ.');
    }
    return trimmed;
  }

  static Future<void> load() async {
    final prefs = await SharedPreferences.getInstance();
    final saved = prefs.getString(_prefKey);
    if (saved != null && saved.isNotEmpty) {
      try {
        _baseUrl = normalizeUrl(saved);
        return;
      } catch (_) {}
    }
    _baseUrl = useAndroidEmulator ? emulatorDefaultUrl : usbDefaultUrl;
  }

  static Future<String> setBaseUrl(String raw) async {
    final normalized = normalizeUrl(raw);
    final prefs = await SharedPreferences.getInstance();
    await prefs.setString(_prefKey, normalized);
    _baseUrl = normalized;
    return normalized;
  }
}
