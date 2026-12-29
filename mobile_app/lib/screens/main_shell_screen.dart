import 'package:flutter/material.dart';
import 'history/history_screen.dart';
import 'ocr_scan_screen.dart';
import 'product/search_screen.dart';
import 'profile/profile_screen.dart';
import 'scan_barcode_screen.dart';

class MainShellScreen extends StatefulWidget {
  final int initialIndex;

  const MainShellScreen({super.key, this.initialIndex = 0});

  @override
  State<MainShellScreen> createState() => _MainShellScreenState();
}

class _MainShellScreenState extends State<MainShellScreen> {
  late int _currentIndex;
  int _refreshSeed = 0;

  @override
  void initState() {
    super.initState();
    _currentIndex = widget.initialIndex;
  }

  void _onAuthChanged() {
    setState(() => _refreshSeed++);
  }

  @override
  Widget build(BuildContext context) {
    final pages = [
      const ScanBarcodeScreen(),
      const SearchScreen(),
      const OcrScanScreen(),
      HistoryScreen(key: ValueKey('hist_$_refreshSeed')),
      ProfileScreen(key: ValueKey('prof_$_refreshSeed'), onAuthChanged: _onAuthChanged),
    ];

    return Scaffold(
      body: IndexedStack(
        index: _currentIndex,
        children: pages,
      ),
      bottomNavigationBar: NavigationBar(
        selectedIndex: _currentIndex,
        onDestinationSelected: (index) {
          setState(() {
            _currentIndex = index;
            if (index >= 3) {
              _refreshSeed++;
            }
          });
        },
        destinations: const [
          NavigationDestination(
            icon: Icon(Icons.qr_code_scanner),
            label: 'Mã vạch',
          ),
          NavigationDestination(
            icon: Icon(Icons.search),
            label: 'Tìm kiếm',
          ),
          NavigationDestination(
            icon: Icon(Icons.document_scanner_outlined),
            label: 'OCR',
          ),
          NavigationDestination(
            icon: Icon(Icons.history),
            label: 'Lịch sử',
          ),
          NavigationDestination(
            icon: Icon(Icons.person_outline),
            selectedIcon: Icon(Icons.person),
            label: 'Cá nhân',
          ),
        ],
      ),
    );
  }
}
