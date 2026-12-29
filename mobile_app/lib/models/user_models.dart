class UserAccount {
  final int userId;
  final String fullName;
  final String email;
  final String? phoneNumber;
  final String role;
  final String status;

  UserAccount({
    required this.userId,
    required this.fullName,
    required this.email,
    this.phoneNumber,
    required this.role,
    required this.status,
  });

  factory UserAccount.fromJson(Map<String, dynamic> json) {
    return UserAccount(
      userId: (json['userId'] is int)
          ? json['userId'] as int
          : int.tryParse((json['userId'] ?? '0').toString()) ?? 0,
      fullName: (json['fullName'] ?? '').toString(),
      email: (json['email'] ?? '').toString(),
      phoneNumber: json['phoneNumber']?.toString(),
      role: (json['role'] ?? 'USER').toString(),
      status: (json['status'] ?? 'HOAT_DONG').toString(),
    );
  }

  Map<String, dynamic> toJson() => {
        'userId': userId,
        'fullName': fullName,
        'email': email,
        'phoneNumber': phoneNumber,
        'role': role,
        'status': status,
      };
}

class HealthProfile {
  final int userId;
  final String fullName;
  final String email;
  final String? phoneNumber;
  final String? ngaySinh; // YYYY-MM-DD
  final String? gioiTinh;
  final String? loaiDa;
  final String? ghiChu;

  HealthProfile({
    required this.userId,
    required this.fullName,
    required this.email,
    this.phoneNumber,
    this.ngaySinh,
    this.gioiTinh,
    this.loaiDa,
    this.ghiChu,
  });

  factory HealthProfile.fromJson(Map<String, dynamic> json) {
    return HealthProfile(
      userId: (json['userId'] is int)
          ? json['userId'] as int
          : int.tryParse((json['userId'] ?? '0').toString()) ?? 0,
      fullName: (json['fullName'] ?? '').toString(),
      email: (json['email'] ?? '').toString(),
      phoneNumber: json['phoneNumber']?.toString(),
      ngaySinh: json['ngaySinh']?.toString(),
      gioiTinh: json['gioiTinh']?.toString(),
      loaiDa: json['loaiDa']?.toString(),
      ghiChu: json['ghiChu']?.toString(),
    );
  }
}

class WatchGroup {
  final int targetId;
  final String code;
  final String name;
  final String type;
  final String? description;
  bool isSelected;

  WatchGroup({
    required this.targetId,
    required this.code,
    required this.name,
    required this.type,
    this.description,
    required this.isSelected,
  });

  factory WatchGroup.fromJson(Map<String, dynamic> json) {
    return WatchGroup(
      targetId: (json['targetId'] is int)
          ? json['targetId'] as int
          : int.tryParse((json['targetId'] ?? '0').toString()) ?? 0,
      code: (json['code'] ?? '').toString(),
      name: (json['name'] ?? '').toString(),
      type: (json['type'] ?? '').toString(),
      description: json['description']?.toString(),
      isSelected: json['isSelected'] == true,
    );
  }
}

class UserAllergy {
  final int id;
  final int allergyId;
  final String allergyName;
  final String? severity;
  final String? note;

  UserAllergy({
    required this.id,
    required this.allergyId,
    required this.allergyName,
    this.severity,
    this.note,
  });

  factory UserAllergy.fromJson(Map<String, dynamic> json) {
    return UserAllergy(
      id: (json['id'] is int) ? json['id'] as int : int.tryParse((json['id'] ?? '0').toString()) ?? 0,
      allergyId: (json['allergyId'] is int)
          ? json['allergyId'] as int
          : int.tryParse((json['allergyId'] ?? '0').toString()) ?? 0,
      allergyName: (json['allergyName'] ?? '').toString(),
      severity: json['severity']?.toString(),
      note: json['note']?.toString(),
    );
  }
}

class AllergyCatalogItem {
  final int allergyId;
  final String name;
  final String? description;

  AllergyCatalogItem({
    required this.allergyId,
    required this.name,
    this.description,
  });

  factory AllergyCatalogItem.fromJson(Map<String, dynamic> json) {
    return AllergyCatalogItem(
      allergyId: (json['allergyId'] is int)
          ? json['allergyId'] as int
          : int.tryParse((json['allergyId'] ?? '0').toString()) ?? 0,
      name: (json['name'] ?? '').toString(),
      description: json['description']?.toString(),
    );
  }
}
