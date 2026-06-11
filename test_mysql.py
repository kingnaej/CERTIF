import mysql.connector

# Test 1 : Mot de passe VIDE (XAMPP par défaut)
try:
    conn = mysql.connector.connect(
        host="localhost",
        port=3306,
        user="root",
        password="",
        database="certificats"
    )
    print("✅ CONNEXION OK avec mot de passe VIDE")
    conn.close()
except Exception as e:
    print(f"❌ VIDE échoue : {e}")

# Test 2 : Mot de passe "root"
try:
    conn = mysql.connector.connect(
        host="localhost",
        port=3306,
        user="root",
        password="root",
        database="certificats"
    )
    print("✅ CONNEXION OK avec mot de passe 'root'")
    conn.close()
except Exception as e:
    print(f"❌ 'root' échoue : {e}")