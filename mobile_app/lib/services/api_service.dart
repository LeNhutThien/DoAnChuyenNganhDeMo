import '../models/analysis_models.dart';
import '../models/contribution_models.dart';
import '../models/history_models.dart';
import '../models/product_models.dart';
import '../models/user_models.dart';
import 'api_client.dart';

class ApiService {
  final ApiClient _client = ApiClient.instance;

  Future<String?> getToken() => _client.getToken();
  Future<bool> isLoggedIn() => _client.isLoggedIn();

  Future<UserAccount?> getCurrentUser() async {
    final json = await _client.getSavedUserJson();
    if (json == null) return null;
    return UserAccount.fromJson(json);
  }

  // ==================== AUTH ====================

  Future<UserAccount> login(String email, String password) async {
    final data = await _client.post(
      '/api/auth/login',
      body: {'email': email.trim(), 'password': password},
      requiresAuth: false,
      includeAuth: false,
    ) as Map<String, dynamic>;

    final token = (data['accessToken'] ?? '').toString();
    final userJson = (data['user'] as Map<String, dynamic>? ?? {});
    if (token.isEmpty) {
      throw ApiException('API không trả về JWT token.');
    }
    await _client.saveSession(token, userJson);
    return UserAccount.fromJson(userJson);
  }

  Future<UserAccount> register({
    required String fullName,
    required String email,
    required String password,
    String? phoneNumber,
  }) async {
    final data = await _client.post(
      '/api/auth/register',
      body: {
        'fullName': fullName.trim(),
        'email': email.trim(),
        'password': password,
        if (phoneNumber != null && phoneNumber.trim().isNotEmpty)
          'phoneNumber': phoneNumber.trim(),
      },
      requiresAuth: false,
      includeAuth: false,
    ) as Map<String, dynamic>;

    final token = (data['accessToken'] ?? '').toString();
    final userJson = (data['user'] as Map<String, dynamic>? ?? {});
    if (token.isEmpty) {
      throw ApiException('API không trả về JWT token.');
    }
    await _client.saveSession(token, userJson);
    return UserAccount.fromJson(userJson);
  }

  Future<void> logout() async {
    try {
      if (await isLoggedIn()) {
        await _client.post('/api/auth/logout', requiresAuth: true);
      }
    } catch (_) {
      // Ignore network/expired error during logout; still clear local session.
    } finally {
      await _client.clearSession();
    }
  }

  Future<void> changePassword(String currentPassword, String newPassword) async {
    await _client.put(
      '/api/auth/change-password',
      body: {'currentPassword': currentPassword, 'newPassword': newPassword},
      requiresAuth: true,
    );
  }

  // ==================== USER PROFILE & HEALTH ====================

  Future<HealthProfile> getHealthProfile() async {
    final data = await _client.get('/api/users/health-profile', requiresAuth: true)
        as Map<String, dynamic>;
    return HealthProfile.fromJson(data);
  }

  Future<HealthProfile> updateHealthProfile({
    String? fullName,
    String? phoneNumber,
    String? ngaySinh,
    String? gioiTinh,
    String? loaiDa,
    String? ghiChu,
  }) async {
    final data = await _client.put(
      '/api/users/health-profile',
      body: {
        'fullName': ?fullName,
        'phoneNumber': ?phoneNumber,
        'ngaySinh': ngaySinh,
        'gioiTinh': gioiTinh,
        'loaiDa': loaiDa,
        'ghiChu': ghiChu,
      },
      requiresAuth: true,
    ) as Map<String, dynamic>;
    return HealthProfile.fromJson(data);
  }

  Future<List<WatchGroup>> getWatchGroups() async {
    final data = await _client.get('/api/users/watch-groups', requiresAuth: true)
        as List<dynamic>? ?? [];
    return data.map((e) => WatchGroup.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<WatchGroup>> updateWatchGroups(List<String> codes) async {
    final data = await _client.put(
      '/api/users/watch-groups',
      body: {'codes': codes},
      requiresAuth: true,
    ) as List<dynamic>? ?? [];
    return data.map((e) => WatchGroup.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<UserAllergy>> getUserAllergies() async {
    final data = await _client.get('/api/users/allergies', requiresAuth: true)
        as List<dynamic>? ?? [];
    return data.map((e) => UserAllergy.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<List<AllergyCatalogItem>> getAllergyCatalog() async {
    final data = await _client.get('/api/allergies') as List<dynamic>? ?? [];
    return data
        .map((e) => AllergyCatalogItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<UserAllergy> addAllergy({
    required int allergyId,
    String? severity,
    String? note,
  }) async {
    final data = await _client.post(
      '/api/users/allergies',
      body: {
        'allergyId': allergyId,
        if (severity != null && severity.isNotEmpty) 'severity': severity,
        if (note != null && note.trim().isNotEmpty) 'note': note.trim(),
      },
      requiresAuth: true,
    ) as Map<String, dynamic>;
    return UserAllergy.fromJson(data);
  }

  Future<void> deleteAllergy(int id) async {
    await _client.delete('/api/users/allergies/$id', requiresAuth: true);
  }

  Future<void> deleteAccount(String confirmPassword) async {
    await _client.delete(
      '/api/users/me',
      body: {'confirmPassword': confirmPassword},
      requiresAuth: true,
    );
    await _client.clearSession();
  }

  // ==================== ANALYSIS (PHASE 1 + 2) ====================

  /// POST /api/analyze/barcode
  Future<AnalysisResult> analyzeBarcode(String barcode, {int? productTypeId}) async {
    final data = await _client.post(
      '/api/analyze/barcode',
      body: {
        'barcode': barcode.trim(),
        'productTypeId': ?productTypeId,
      },
      requiresAuth: false,
      includeAuth: true,
    ) as Map<String, dynamic>;
    return AnalysisResult.fromJson(data);
  }

  /// POST /api/analyze/ocr
  Future<AnalysisResult> analyzeText(String ingredientText, {int productTypeId = 1}) async {
    final data = await _client.post(
      '/api/analyze/ocr',
      body: {
        'productTypeId': productTypeId,
        'ocrText': ingredientText,
      },
      requiresAuth: false,
      includeAuth: true,
    ) as Map<String, dynamic>;
    return AnalysisResult.fromJson(data);
  }

  /// GET /api/products/{id}/alternatives
  Future<List<AlternativeProduct>> getAlternatives(int productId) async {
    try {
      final data = await _client.get('/api/products/$productId/alternatives')
          as List<dynamic>? ?? [];
      return data
          .map((e) => AlternativeProduct.fromJson(e as Map<String, dynamic>))
          .toList();
    } catch (_) {
      return [];
    }
  }

  // ==================== PRODUCTS & CATEGORIES ====================

  Future<PagedResult<ProductSummary>> searchProducts({
    String? q,
    String? type,
    int? categoryId,
    int page = 1,
    int pageSize = 20,
  }) async {
    final params = <String, String>{
      'page': page.toString(),
      'pageSize': pageSize.toString(),
      if (q != null && q.trim().isNotEmpty) 'q': q.trim(),
      if (type != null && type.trim().isNotEmpty) 'type': type.trim(),
      if (categoryId != null) 'categoryId': categoryId.toString(),
    };

    final data = await _client.get('/api/products/search', queryParameters: params)
        as Map<String, dynamic>;
    final rawItems = data['items'] as List<dynamic>? ?? [];
    return PagedResult<ProductSummary>(
      items: rawItems.map((e) => ProductSummary.fromJson(e as Map<String, dynamic>)).toList(),
      page: (data['page'] is int) ? data['page'] as int : page,
      pageSize: (data['pageSize'] is int) ? data['pageSize'] as int : pageSize,
      totalCount: (data['totalCount'] is int) ? data['totalCount'] as int : rawItems.length,
      totalPages: (data['totalPages'] is int) ? data['totalPages'] as int : 1,
    );
  }

  Future<List<CategoryItem>> getCategories({String? type, int? productTypeId}) async {
    final params = <String, String>{
      if (type != null && type.trim().isNotEmpty) 'type': type.trim(),
      if (productTypeId != null) 'productTypeId': productTypeId.toString(),
    };
    final data = await _client.get(
      '/api/categories',
      queryParameters: params.isEmpty ? null : params,
    ) as List<dynamic>? ?? [];
    return data.map((e) => CategoryItem.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<ProductDetail> getProductDetail(int productId) async {
    final data = await _client.get('/api/products/$productId') as Map<String, dynamic>;
    return ProductDetail.fromJson(data);
  }

  // ==================== CONTRIBUTIONS ====================

  Future<CreateContributionResponse> createContribution({
    String? barcode,
    required String productType,
    required String productName,
    required int categoryId,
    String? brand,
    String? manufacturer,
    String? origin,
    String? rawIngredients,
    List<String> imagePaths = const [],
  }) async {
    final fields = <String, String>{
      'loaiSanPham': productType,
      'tenSanPham': productName.trim(),
      'maDanhMuc': categoryId.toString(),
      if (barcode != null && barcode.trim().isNotEmpty) 'maVach': barcode.trim(),
      if (brand != null && brand.trim().isNotEmpty) 'thuongHieu': brand.trim(),
      if (manufacturer != null && manufacturer.trim().isNotEmpty) 'nhaSanXuat': manufacturer.trim(),
      if (origin != null && origin.trim().isNotEmpty) 'xuatXu': origin.trim(),
      if (rawIngredients != null && rawIngredients.trim().isNotEmpty)
        'nguyenVanThanhPhan': rawIngredients.trim(),
    };

    final data = await _client.postMultipart(
      '/api/contributions',
      fields: fields,
      filePaths: imagePaths,
      fileFieldName: 'images',
      requiresAuth: true,
    ) as Map<String, dynamic>;

    return CreateContributionResponse.fromJson(data);
  }

  Future<List<ContributionItem>> getMyContributions() async {
    final data = await _client.get('/api/contributions/my', requiresAuth: true)
        as List<dynamic>? ?? [];
    return data
        .map((e) => ContributionItem.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  // ==================== HISTORY ====================

  Future<List<ScanHistorySummary>> getHistory({int page = 1, int pageSize = 30}) async {
    final data = await _client.get(
      '/api/analysis/history',
      queryParameters: {
        'page': page.toString(),
        'pageSize': pageSize.toString(),
      },
      requiresAuth: true,
    ) as Map<String, dynamic>;

    final items = data['items'] as List<dynamic>? ?? [];
    return items
        .map((e) => ScanHistorySummary.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<ScanHistoryDetail> getHistoryDetail(int historyId) async {
    final data = await _client.get(
      '/api/analysis/history/$historyId',
      requiresAuth: true,
    ) as Map<String, dynamic>;
    return ScanHistoryDetail.fromJson(data);
  }

  Future<void> deleteHistoryItem(int historyId) async {
    await _client.delete('/api/analysis/history/$historyId', requiresAuth: true);
  }

  Future<void> clearHistory() async {
    await _client.delete('/api/analysis/history', requiresAuth: true);
  }

  // ==================== FAVORITES ====================

  Future<List<FavoriteItem>> getFavorites() async {
    final data = await _client.get('/api/favorites', requiresAuth: true)
        as List<dynamic>? ?? [];
    return data.map((e) => FavoriteItem.fromJson(e as Map<String, dynamic>)).toList();
  }

  Future<void> addFavorite(int productId) async {
    await _client.post(
      '/api/favorites',
      body: {'productId': productId},
      requiresAuth: true,
    );
  }

  Future<void> removeFavorite(int productId) async {
    await _client.delete('/api/favorites/$productId', requiresAuth: true);
  }
}
