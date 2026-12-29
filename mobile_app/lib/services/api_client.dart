import 'dart:convert';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';
import 'package:http/http.dart' as http;
import '../config.dart';

class ApiException implements Exception {
  final String message;
  final int? statusCode;
  final String? errorCode;

  ApiException(this.message, {this.statusCode, this.errorCode});

  @override
  String toString() => message;
}

class UnauthorizedException extends ApiException {
  UnauthorizedException([super.message = 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.'])
      : super(statusCode: 401, errorCode: 'UNAUTHORIZED');
}

class ApiClient {
  ApiClient._();
  static final ApiClient instance = ApiClient._();

  static const String _tokenKey = 'jwt_token';
  static const String _userKey = 'user_account_json';

  final FlutterSecureStorage _storage = const FlutterSecureStorage(
    aOptions: AndroidOptions(encryptedSharedPreferences: true),
  );

  Future<String?> getToken() async {
    return _storage.read(key: _tokenKey);
  }

  Future<bool> isLoggedIn() async {
    final token = await getToken();
    return token != null && token.isNotEmpty;
  }

  Future<void> saveSession(String token, Map<String, dynamic> userJson) async {
    await _storage.write(key: _tokenKey, value: token);
    await _storage.write(key: _userKey, value: jsonEncode(userJson));
  }

  Future<Map<String, dynamic>?> getSavedUserJson() async {
    final raw = await _storage.read(key: _userKey);
    if (raw == null || raw.isEmpty) return null;
    try {
      final decoded = jsonDecode(raw);
      if (decoded is Map<String, dynamic>) return decoded;
    } catch (_) {}
    return null;
  }

  Future<void> clearSession() async {
    await _storage.delete(key: _tokenKey);
    await _storage.delete(key: _userKey);
  }

  Future<Map<String, String>> _buildHeaders({bool includeAuth = true}) async {
    final headers = <String, String>{
      'Content-Type': 'application/json',
      'Accept': 'application/json',
    };
    if (includeAuth) {
      final token = await getToken();
      if (token != null && token.isNotEmpty) {
        headers['Authorization'] = 'Bearer $token';
      }
    }
    return headers;
  }

  Uri _buildUri(String path, [Map<String, String>? queryParameters]) {
    final normalizedPath = path.startsWith('/') ? path : '/$path';
    return Uri.parse('${ApiConfig.baseUrl}$normalizedPath')
        .replace(queryParameters: queryParameters);
  }

  Future<dynamic> get(
    String path, {
    Map<String, String>? queryParameters,
    bool requiresAuth = false,
  }) async {
    final headers = await _buildHeaders();
    if (requiresAuth && !headers.containsKey('Authorization')) {
      throw UnauthorizedException('Bạn cần đăng nhập để thực hiện thao tác này.');
    }

    final response = await http
        .get(_buildUri(path, queryParameters), headers: headers)
        .timeout(const Duration(seconds: 12));
    return _handleResponse(response, requiresAuth: requiresAuth);
  }

  Future<dynamic> post(
    String path, {
    Object? body,
    bool requiresAuth = false,
    bool includeAuth = true,
  }) async {
    final headers = await _buildHeaders(includeAuth: includeAuth);
    if (requiresAuth && !headers.containsKey('Authorization')) {
      throw UnauthorizedException('Bạn cần đăng nhập để thực hiện thao tác này.');
    }

    final response = await http
        .post(
          _buildUri(path),
          headers: headers,
          body: body == null ? null : jsonEncode(body),
        )
        .timeout(const Duration(seconds: 15));
    return _handleResponse(response, requiresAuth: requiresAuth);
  }

  Future<dynamic> put(
    String path, {
    Object? body,
    bool requiresAuth = true,
  }) async {
    final headers = await _buildHeaders();
    if (requiresAuth && !headers.containsKey('Authorization')) {
      throw UnauthorizedException('Bạn cần đăng nhập để thực hiện thao tác này.');
    }

    final response = await http
        .put(
          _buildUri(path),
          headers: headers,
          body: body == null ? null : jsonEncode(body),
        )
        .timeout(const Duration(seconds: 12));
    return _handleResponse(response, requiresAuth: requiresAuth);
  }

  Future<dynamic> delete(
    String path, {
    Object? body,
    bool requiresAuth = true,
  }) async {
    final headers = await _buildHeaders();
    if (requiresAuth && !headers.containsKey('Authorization')) {
      throw UnauthorizedException('Bạn cần đăng nhập để thực hiện thao tác này.');
    }

    final response = await http
        .delete(
          _buildUri(path),
          headers: headers,
          body: body == null ? null : jsonEncode(body),
        )
        .timeout(const Duration(seconds: 12));
    return _handleResponse(response, requiresAuth: requiresAuth);
  }

  Future<dynamic> postMultipart(
    String path, {
    required Map<String, String> fields,
    List<String> filePaths = const [],
    String fileFieldName = 'images',
    bool requiresAuth = true,
  }) async {
    final token = await getToken();
    if (requiresAuth && (token == null || token.isEmpty)) {
      throw UnauthorizedException('Bạn cần đăng nhập để thực hiện thao tác này.');
    }

    final request = http.MultipartRequest('POST', _buildUri(path));
    request.headers['Accept'] = 'application/json';
    if (token != null && token.isNotEmpty) {
      request.headers['Authorization'] = 'Bearer $token';
    }
    request.fields.addAll(fields);

    for (final filePath in filePaths) {
      request.files.add(await http.MultipartFile.fromPath(fileFieldName, filePath));
    }

    final streamed = await request.send().timeout(const Duration(seconds: 30));
    final response = await http.Response.fromStream(streamed);
    return _handleResponse(response, requiresAuth: requiresAuth);
  }

  Future<dynamic> _handleResponse(http.Response response, {required bool requiresAuth}) async {
    if (response.statusCode == 401) {
      if (requiresAuth) {
        await clearSession();
        throw UnauthorizedException();
      }
      final msg = _extractMessage(response.body, 'Email hoặc mật khẩu không chính xác.');
      throw ApiException(msg, statusCode: 401, errorCode: _extractErrorCode(response.body));
    }

    if (response.statusCode < 200 || response.statusCode >= 300) {
      final msg = _extractMessage(
        response.body,
        'Yêu cầu thất bại (${response.statusCode}).',
      );
      throw ApiException(
        msg,
        statusCode: response.statusCode,
        errorCode: _extractErrorCode(response.body),
      );
    }

    if (response.body.isEmpty) return null;
    final decoded = jsonDecode(response.body);
    if (decoded is Map<String, dynamic> && decoded.containsKey('success')) {
      if (decoded['success'] == false) {
        throw ApiException(
          (decoded['message'] ?? 'Có lỗi xảy ra.').toString(),
          statusCode: response.statusCode,
          errorCode: decoded['errorCode']?.toString(),
        );
      }
      return decoded['data'];
    }
    return decoded;
  }

  String _extractMessage(String body, String fallback) {
    try {
      final decoded = jsonDecode(body);
      if (decoded is Map<String, dynamic>) {
        final msg = decoded['message'] ?? decoded['title'] ?? decoded['error'];
        if (msg != null && msg.toString().isNotEmpty) {
          return msg.toString();
        }
      }
    } catch (_) {}
    return fallback;
  }

  String? _extractErrorCode(String body) {
    try {
      final decoded = jsonDecode(body);
      if (decoded is Map<String, dynamic>) {
        return decoded['errorCode']?.toString();
      }
    } catch (_) {}
    return null;
  }
}
