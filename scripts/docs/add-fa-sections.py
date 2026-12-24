#!/usr/bin/env python3

import os
import sys
from pathlib import Path

def get_required_sections():
    return [
        "## Purpose",
        "## Scope",
        "## Prerequisites",
        "## Configuration",
        "## Run / Usage",
        "## Validation / Verification",
        "## Troubleshooting",
        "## Change Log",
        "## Ownership"
    ]

def get_section_placeholder(section_name):
    """Get placeholder text for each section."""
    placeholders = {
        "## Purpose": "هدف اصلی و کاربرد این بخش یا ماژول.",
        "## Scope": "محدوده و بازه تاثیر این بخش.",
        "## Prerequisites": "پیش‌نیازهای لازم برای استفاده یا اجرای این بخش.",
        "## Configuration": "راهنمای تنظیمات و پیکربندی.",
        "## Run / Usage": "راهنمای اجرا و نحوه استفاده.",
        "## Validation / Verification": "فرآیند اعتبارسنجی و تصدیق.",
        "## Troubleshooting": "راهنمای حل مشکلات عام.",
        "## Change Log": "سابقه تغییرات و نسخه‌های این بخش.",
        "## Ownership": "مسئول و نگهداری.",
    }
    return placeholders.get(section_name, "محتوای بخش.")

def add_missing_sections(filepath):
    """Add missing sections to a file."""
    try:
        with open(filepath, 'r', encoding='utf-8') as f:
            content = f.read()
    except Exception as e:
        print(f"[ERROR] Failed to read {filepath}: {e}")
        return False
    
    required_sections = get_required_sections()
    new_sections_added = []
    
    for section in required_sections:
        if f"\n{section}\n" not in content and not content.startswith(f"{section}\n"):
            # Section is missing
            placeholder = get_section_placeholder(section)
            new_section = f"\n{section}\n\n{placeholder}"
            content += new_section
            new_sections_added.append(section.replace("## ", ""))
    
    if new_sections_added:
        try:
            with open(filepath,'w', encoding='utf-8') as f:
                f.write(content)
            return True, new_sections_added
        except Exception as e:
            print(f"[ERROR] Failed to write {filepath}: {e}")
            return False, []
    
    return False, []

def main():
    base_dir = Path('/Volumes/Personal/Projects/corevia/corevia-market')
    
    # Find all FA files
    fa_files = sorted([f for f in base_dir.glob('**/*.fa.md') 
                      if 'node_modules' not in str(f)])
    
    print(f"[INFO] Processing {len(fa_files)} FA files...")
    
    total_added = 0
    files_modified = 0
    
    for filepath in fa_files:
        success, sections = add_missing_sections(str(filepath))
        if success:
            files_modified += 1
            for section in sections:
                print(f"[ADDED] {section} in {filepath.relative_to(base_dir)}")
                total_added += 1
    
    print(f"\n[INFO] Summary:")
    print(f"[INFO] Files modified: {files_modified}")
    print(f"[INFO] Sections added: {total_added}")

if __name__ == '__main__':
    main()
