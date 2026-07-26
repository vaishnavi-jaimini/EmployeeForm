// Employee Master - client-side behaviour
// Handles input masking, the temporary education grid, mandatory-field
// pop-ups and AJAX save/delete against the EmployeeController.
(function () {
    "use strict";

    const $modal = new bootstrap.Modal(document.getElementById("employeeModal"));
    const $alertModal = new bootstrap.Modal(document.getElementById("alertModal"));
    const $deleteModal = new bootstrap.Modal(document.getElementById("deleteModal"));

    const token = () =>
        document.querySelector('input[name="__RequestVerificationToken"]').value;

    const PLACEHOLDER = document.getElementById("photoPreview").src;
    let education = [];      // temporary grid rows
    let deleteId = null;

    // ---------- pop-up helper ----------
    function popup(messages, title) {
        const list = document.getElementById("alertList");
        list.innerHTML = "";
        (Array.isArray(messages) ? messages : [messages]).forEach(m => {
            const li = document.createElement("li");
            li.textContent = m;
            list.appendChild(li);
        });
        document.getElementById("alertTitle").textContent = title || "Please check";
        $alertModal.show();
    }

    // ---------- input masking ----------
    // Names: letters only.
    document.querySelectorAll(".name-input").forEach(inp => {
        inp.addEventListener("keypress", e => {
            if (!/[A-Za-z]/.test(e.key)) e.preventDefault();
        });
        inp.addEventListener("paste", e => {
            const text = (e.clipboardData || window.clipboardData).getData("text");
            if (!/^[A-Za-z]*$/.test(text)) e.preventDefault();
        });
    });

    // Contact: digits only, max 10.
    const contact = document.getElementById("ContactNo");
    contact.addEventListener("keypress", e => {
        if (!/[0-9]/.test(e.key)) e.preventDefault();
    });
    contact.addEventListener("input", () => {
        contact.value = contact.value.replace(/\D/g, "").slice(0, 10);
    });

    // DOB -> Age (read only).
    const dob = document.getElementById("DateOfBirth");
    dob.addEventListener("change", computeAge);
    function computeAge() {
        const age = document.getElementById("Age");
        if (!dob.value) { age.value = ""; return; }
        const b = new Date(dob.value), t = new Date();
        let a = t.getFullYear() - b.getFullYear();
        const m = t.getMonth() - b.getMonth();
        if (m < 0 || (m === 0 && t.getDate() < b.getDate())) a--;
        age.value = a >= 0 ? a : "";
    }

    // Photo preview + PNG/JPG guard.
    const photo = document.getElementById("Photo");
    photo.addEventListener("change", () => {
        const f = photo.files[0];
        if (!f) { return; }
        const ok = ["image/png", "image/jpeg", "image/jpg"].includes(f.type)
            && /\.(png|jpe?g)$/i.test(f.name);
        if (!ok) {
            popup("Photo must be a PNG or JPG image.");
            photo.value = "";
            document.getElementById("photoPreview").src = PLACEHOLDER;
            return;
        }
        document.getElementById("photoPreview").src = URL.createObjectURL(f);
    });

    // ---------- education temporary grid ----------
    document.getElementById("btnAddEdu").addEventListener("click", () => {
        const degree = document.getElementById("eduDegree").value.trim();
        const year = parseInt(document.getElementById("eduYear").value, 10);
        const pct = parseFloat(document.getElementById("eduPct").value);

        const errors = [];
        if (!degree) errors.push("Degree is required.");
        if (!year || year < 1950 || year > 2100) errors.push("Enter a valid passing year.");
        if (isNaN(pct) || pct < 0 || pct > 100) errors.push("Percentage must be 0-100.");
        if (errors.length) { popup(errors); return; }

        education.push({ degree, passingYear: year, percentage: pct });
        renderEducation();
        document.getElementById("eduDegree").value = "";
        document.getElementById("eduYear").value = "";
        document.getElementById("eduPct").value = "";
    });

    function renderEducation() {
        const body = document.querySelector("#eduGrid tbody");
        body.innerHTML = "";
        education.forEach((row, i) => {
            const tr = document.createElement("tr");
            tr.innerHTML =
                `<td>${escapeHtml(row.degree)}</td><td>${row.passingYear}</td>` +
                `<td>${row.percentage}</td>` +
                `<td><button type="button" class="btn btn-sm btn-outline-danger" data-i="${i}">x</button></td>`;
            tr.querySelector("button").addEventListener("click", () => {
                education.splice(i, 1); renderEducation();
            });
            body.appendChild(tr);
        });
    }

    function escapeHtml(s) {
        return s.replace(/[&<>"']/g, c =>
            ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" }[c]));
    }

    // ---------- open add / edit ----------
    document.getElementById("btnAdd").addEventListener("click", () => openForm());

    document.querySelectorAll(".btn-edit").forEach(b =>
        b.addEventListener("click", () => openForm(b.dataset.id)));

    function resetForm() {
        document.getElementById("employeeForm").reset();
        document.getElementById("Id").value = "0";
        document.getElementById("Age").value = "";
        document.getElementById("photoPreview").src = PLACEHOLDER;
        education = [];
        renderEducation();
    }

    function openForm(id) {
        resetForm();
        if (!id) {
            document.getElementById("modalTitle").textContent = "Add Employee";
            $modal.show();
            return;
        }
        document.getElementById("modalTitle").textContent = "Edit Employee";
        fetch(`/Employee/Get?id=${id}`)
            .then(r => r.json())
            .then(d => {
                document.getElementById("Id").value = d.id;
                document.getElementById("EmployeeCode").value = d.employeeCode;
                document.getElementById("FirstName").value = d.firstName;
                document.getElementById("MiddleName").value = d.middleName || "";
                document.getElementById("LastName").value = d.lastName;
                document.getElementById("DateOfBirth").value = d.dateOfBirth;
                document.getElementById("Gender").value = d.gender;
                document.getElementById("ContactNo").value = d.contactNo;
                document.getElementById("Email").value = d.email;
                if (d.photoPath) document.getElementById("photoPreview").src = d.photoPath;
                computeAge();
                education = (d.educations || []).map(e => ({
                    degree: e.degree, passingYear: e.passingYear, percentage: e.percentage
                }));
                renderEducation();
                $modal.show();
            });
    }

    // ---------- client validation (mandatory + format) ----------
    function validate() {
        const errors = [];
        const val = id => document.getElementById(id).value.trim();

        // Mandatory: Name, DOB, Contact.
        if (!val("FirstName")) errors.push("First name is required.");
        if (!val("LastName")) errors.push("Last name is required.");
        if (!val("DateOfBirth")) errors.push("Date of birth is required.");
        if (!val("ContactNo")) errors.push("Contact number is required.");

        // Format rules.
        const nameRe = /^[A-Za-z]+$/;
        if (val("FirstName") && !nameRe.test(val("FirstName")))
            errors.push("First name may contain letters only.");
        if (val("MiddleName") && !/^[A-Za-z]+$/.test(val("MiddleName")))
            errors.push("Middle name may contain letters only.");
        if (val("LastName") && !nameRe.test(val("LastName")))
            errors.push("Last name may contain letters only.");

        if (val("ContactNo") && !/^\d{10}$/.test(val("ContactNo")))
            errors.push("Contact number must be exactly 10 digits.");

        if (!val("Gender")) errors.push("Gender is required.");

        const email = val("Email");
        if (!email) errors.push("Email is required.");
        else if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email))
            errors.push("Enter a valid email address (must contain @ and a dot).");

        if (val("DateOfBirth")) {
            const b = new Date(val("DateOfBirth")), t = new Date();
            if (b > t) errors.push("Date of birth cannot be a future date.");
            const eighteen = new Date(b.getFullYear() + 18, b.getMonth(), b.getDate());
            if (eighteen > t) errors.push("Employee must be at least 18 years old.");
        }
        return errors;
    }

    // ---------- save ----------
    document.getElementById("employeeForm").addEventListener("submit", e => {
        e.preventDefault();
        const errors = validate();
        if (errors.length) { popup(errors); return; }

        const fd = new FormData(document.getElementById("employeeForm"));
        fd.append("educationsJson", JSON.stringify(education));
        fd.append("__RequestVerificationToken", token());

        const btn = document.getElementById("btnSave");
        btn.disabled = true;

        const isEdit = document.getElementById("Id").value !== "0";
        fetch("/Employee/Save", { method: "POST", body: fd })
            .then(async r => {
                if (r.ok) {
                    sessionStorage.setItem("flashToast", JSON.stringify({
                        message: isEdit ? "Employee updated successfully." : "Employee added successfully.",
                        type: "ok"
                    }));
                    location.reload();
                    return;
                }
                const data = await r.json().catch(() => ({}));
                popup(data.errors || ["Could not save. Please review the form."]);
            })
            .catch(() => popup(["Network error. Please try again."]))
            .finally(() => { btn.disabled = false; });
    });

    // ---------- delete ----------
    document.querySelectorAll(".btn-delete").forEach(b =>
        b.addEventListener("click", () => {
            deleteId = b.dataset.id;
            document.getElementById("deleteName").textContent = b.dataset.name;
            $deleteModal.show();
        }));

    document.getElementById("btnConfirmDelete").addEventListener("click", () => {
        const fd = new FormData();
        fd.append("id", deleteId);
        fd.append("__RequestVerificationToken", token());
        fetch("/Employee/Delete", { method: "POST", body: fd })
            .then(r => {
                if (r.ok) {
                    sessionStorage.setItem("flashToast", JSON.stringify({
                        message: "Employee deleted.", type: "ok"
                    }));
                    location.reload();
                } else { popup(["Could not delete."]); }
            });
    });

    // ---------- live grid search ----------
    const search = document.getElementById("gridSearch");
    if (search) {
        search.addEventListener("input", () => {
            const q = search.value.trim().toLowerCase();
            let visible = 0;
            document.querySelectorAll(".emp-row").forEach(row => {
                const match = row.dataset.search.includes(q);
                row.style.display = match ? "" : "none";
                if (match) visible++;
            });
            const noMatch = document.getElementById("noMatch");
            if (noMatch)
                noMatch.style.display = (visible === 0 && q.length) ? "block" : "none";
        });
    }

    // ---------- deep-link edit (from the Report screen "Edit" button) ----------
    const editId = new URLSearchParams(location.search).get("editId");
    if (editId) openForm(editId);
})();
