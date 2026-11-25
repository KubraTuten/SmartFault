// SmartFault — minimal progressive-enhancement JS.
// No SPA framework: just small helpers on top of Bootstrap 5's bundle.
(function () {
    "use strict";

    // Mobile sidebar toggle (Operations portal).
    document.addEventListener("click", function (e) {
        const toggle = e.target.closest("[data-sf-toggle='sidebar']");
        if (toggle) {
            document.querySelector(".sf-sidebar")?.classList.toggle("show");
            document.querySelector(".sf-backdrop")?.classList.toggle("show");
        }
        if (e.target.closest(".sf-backdrop")) {
            document.querySelector(".sf-sidebar")?.classList.remove("show");
            document.querySelector(".sf-backdrop")?.classList.remove("show");
        }
    });

    // ---------------------------------------------------------------- Phone field
    // Ülke kodu seçici + ulusal numara kutusu (_PhoneField.cshtml). Kutuya yalnızca
    // rakam ve yaygın biçim karakterleri girilebilsin — sunucu zaten normalize eder,
    // bu sadece anında geri bildirim.
    document.querySelectorAll("input.sf-phone-num").forEach(function (input) {
        input.addEventListener("input", function () {
            const cleaned = input.value.replace(/[^\d\s()+\-]/g, "");
            if (cleaned !== input.value) {
                const pos = input.selectionStart - (input.value.length - cleaned.length);
                input.value = cleaned;
                try { input.setSelectionRange(pos, pos); } catch (e) { /* ignore */ }
            }
        });
    });

    // ------------------------------------------------------------- Password match
    // "Confirm password" alanı olan her formda iki alanı karşılaştır; eşleşmezse
    // satır içi uyarı göster ve gönderimi engelle. Sunucu da aynı kuralı uygular.
    document.querySelectorAll("form").forEach(function (form) {
        const confirmField = form.querySelector("input[name='confirmPassword']");
        if (!confirmField) return;

        const primaryField = form.querySelector("input[name='newPassword']")
            || form.querySelector("input[name='password']");
        if (!primaryField) return;

        const note = document.createElement("div");
        note.className = "form-text text-danger sf-pw-note";
        note.style.display = "none";
        note.textContent = "Passwords do not match.";
        confirmField.insertAdjacentElement("afterend", note);

        function mismatch() {
            return confirmField.value.length > 0 && primaryField.value !== confirmField.value;
        }
        function refresh() {
            const bad = mismatch();
            note.style.display = bad ? "" : "none";
            confirmField.classList.toggle("is-invalid", bad);
        }

        primaryField.addEventListener("input", refresh);
        confirmField.addEventListener("input", refresh);
        form.addEventListener("submit", function (e) {
            if (primaryField.value !== confirmField.value) {
                e.preventDefault();
                note.style.display = "";
                confirmField.classList.add("is-invalid");
                confirmField.focus();
            }
        });
    });

    // -------------------------------------------------------- Fault photo upload
    // Client-side kontrol: yalnızca görsel (JPG/PNG/WEBP), dosya başına 5 MB, en
    // fazla 5 dosya. Sunucu (FaultPhotoService) asıl kapıdır; bu anında uyarı verir
    // ve geçersiz seçimde gönderimi engeller.
    const photoInput = document.getElementById("faultPhotos");
    if (photoInput) {
        const MAX_BYTES = 5 * 1024 * 1024;
        const MAX_FILES = 5;
        const ALLOWED_EXT = ["jpg", "jpeg", "png", "webp"];
        const preview = document.getElementById("photoPreview");

        const msg = document.createElement("div");
        msg.className = "form-text text-danger sf-photo-error";
        msg.style.display = "none";
        photoInput.insertAdjacentElement("afterend", msg);

        let photoOk = true;

        function validate() {
            const files = Array.from(photoInput.files || []);
            const errors = [];

            if (files.length > MAX_FILES) {
                errors.push("En fazla " + MAX_FILES + " fotoğraf ekleyebilirsiniz.");
            }
            files.forEach(function (file) {
                const ext = (file.name.split(".").pop() || "").toLowerCase();
                const looksImage = file.type.indexOf("image/") === 0 || ALLOWED_EXT.indexOf(ext) !== -1;
                if (!looksImage || ALLOWED_EXT.indexOf(ext) === -1) {
                    errors.push("“" + file.name + "” desteklenen bir görsel değil; yalnızca JPG, PNG veya WEBP kabul edilir.");
                } else if (file.size > MAX_BYTES) {
                    errors.push("“" + file.name + "” 5 MB'tan büyük.");
                }
            });

            photoOk = errors.length === 0;
            // Dosya adı kullanıcıdan gelir; HTML olarak değil metin olarak yazılır.
            msg.replaceChildren.apply(msg, errors.map(function (e) {
                const line = document.createElement("div");
                line.textContent = e;
                return line;
            }));
            msg.style.display = photoOk ? "none" : "";
            photoInput.classList.toggle("is-invalid", !photoOk);
            return photoOk;
        }

        function renderPreview() {
            if (!preview) return;
            preview.innerHTML = "";
            Array.from(photoInput.files || []).slice(0, MAX_FILES).forEach(function (file) {
                if ((ALLOWED_EXT.indexOf((file.name.split(".").pop() || "").toLowerCase()) === -1)
                    || file.size > MAX_BYTES) return;
                const url = URL.createObjectURL(file);
                const col = document.createElement("div");
                col.className = "col-4 col-sm-3";
                col.innerHTML = '<img src="' + url + '" class="img-fluid rounded border" alt="Seçilen fotoğraf">';
                preview.appendChild(col);
            });
        }

        photoInput.addEventListener("change", function () {
            validate();
            renderPreview();
        });

        const photoForm = photoInput.closest("form");
        if (photoForm) {
            photoForm.addEventListener("submit", function (e) {
                if (!validate()) {
                    e.preventDefault();
                    msg.scrollIntoView({ block: "center" });
                }
            });
        }
    }
})();
